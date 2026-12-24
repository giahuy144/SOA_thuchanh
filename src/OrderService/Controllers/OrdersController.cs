using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderService.Contracts;
using OrderService.Models;
using OrderService.Services;
using SOA.Shared.Json;

namespace OrderService.Controllers;

[ApiController]
[Route("orders")]
[Authorize]
[Produces("application/json")]
public sealed class OrdersController(OrderAppService orders) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<OrderResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> GetAll(CancellationToken ct) =>
        Ok(await orders.GetAllAsync(ct));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> GetById(int id, CancellationToken ct)
    {
        var order = await orders.GetByIdAsync(id, ct);
        return order is null ? NotFound(new { message = $"Không tìm thấy đơn hàng id={id}." }) : Ok(order);
    }

    /// <summary>Tạo đơn hàng (bài 4 & bài 6, hỗ trợ customer_email và items tùy chọn).</summary>
    [HttpPost]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<OrderResponse>> Create([FromBody] CreateOrderRequest request, CancellationToken ct)
    {
        var bearerToken = GetBearerToken();
        try
        {
            var (order, error) = await orders.CreateAsync(request, bearerToken, ct);
            if (error is not null) return BadRequest(new { message = error });
            return CreatedAtAction(nameof(GetById), new { id = order!.Id }, order);
        }
        catch (ProductServiceUnavailableException ex)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new { message = ex.Message });
        }
    }

    /// <summary>
    /// Bài thực hành số 6: thêm sản phẩm vào đơn hàng (POST /order_items).
    /// Chấp nhận { order_id, items: [{ product_id, quantity, unit_price }] },
    /// { order_id, product_id, quantity, unit_price } hoặc truyền order_id qua query.
    /// </summary>
    [HttpPost("/order_items")]
    [HttpPost("{id:int}/order_items")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<OrderResponse>> AddItems(
        [FromBody] JsonElement body, int? id, [FromQuery(Name = "order_id")] int? queryOrderId, CancellationToken ct)
    {
        var (orderId, items, parseError) = ParseAddItems(body, id, queryOrderId);
        if (parseError is not null) return BadRequest(new { message = parseError });

        try
        {
            var (order, error) = await orders.AddItemsAsync(orderId!.Value, items, GetBearerToken(), ct);
            if (error is not null) return BadRequest(new { message = error });
            return Ok(order);
        }
        catch (ProductServiceUnavailableException ex)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new { message = ex.Message });
        }
    }

    /// <summary>
    /// Bài thực hành số 6: cập nhật trạng thái đơn hàng theo đề bài PUT /orders/:id
    /// với tham số status (ví dụ: "completed").
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> Update(
        int id, [FromBody] UpdateOrderStatusRequest request, CancellationToken ct) =>
        await UpdateStatusCore(id, request.Status, ct);

    /// <summary>Giữ nguyên API bài 4: PATCH /orders/{id}/status.</summary>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> UpdateStatus(
        int id, [FromBody] UpdateOrderStatusRequest request, CancellationToken ct) =>
        await UpdateStatusCore(id, request.Status, ct);

    private async Task<ActionResult<OrderResponse>> UpdateStatusCore(int id, string status, CancellationToken ct)
    {
        if (!OrderStatuses.All.Contains(status.Trim()))
            return BadRequest(new { message = $"Trạng thái hợp lệ: {string.Join(", ", OrderStatuses.All.Order())}." });

        var (order, error) = await orders.UpdateStatusAsync(id, status.Trim(), ct);
        if (error is not null) return BadRequest(new { message = error });
        return order is null ? NotFound(new { message = $"Không tìm thấy đơn hàng id={id}." }) : Ok(order);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await orders.DeleteAsync(id, ct)
            ? NoContent()
            : NotFound(new { message = $"Không tìm thấy đơn hàng id={id}." });

    private string GetBearerToken()
    {
        var header = Request.Headers.Authorization.ToString();
        return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header[7..].Trim() : string.Empty;
    }

    private static (int? OrderId, List<AddOrderItemRequest> Items, string? Error) ParseAddItems(
        JsonElement body, int? routeOrderId, int? queryOrderId)
    {
        var normalized = SnakeCaseJson.Normalize(body);
        List<AddOrderItemRequest> items;
        int? orderId = routeOrderId ?? queryOrderId;

        if (normalized.ValueKind == JsonValueKind.Array)
        {
            items = SnakeCaseJson.Deserialize<List<AddOrderItemRequest>>(normalized) ?? [];
        }
        else if (normalized.ValueKind == JsonValueKind.Object)
        {
            if (normalized.TryGetProperty("orderId", out var orderIdProp) && orderIdProp.TryGetInt32(out var parsedId))
                orderId ??= parsedId;

            if (normalized.TryGetProperty("items", out var itemsProp))
                items = SnakeCaseJson.Deserialize<List<AddOrderItemRequest>>(itemsProp) ?? [];
            else if (normalized.TryGetProperty("productId", out _))
                items = [SnakeCaseJson.Deserialize<AddOrderItemRequest>(normalized) ?? new AddOrderItemRequest()];
            else
                return (null, [], "Thiếu danh sách items hoặc product_id trong request.");
        }
        else
        {
            return (null, [], "Nội dung request không hợp lệ.");
        }

        if (orderId is null) return (null, [], "Thiếu order_id (gửi trong body hoặc query ?order_id=...).");
        if (items.Count == 0) return (null, [], "Danh sách items không được rỗng.");
        return (orderId, items, null);
    }
}
