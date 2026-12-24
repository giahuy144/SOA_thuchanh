using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReportService.Contracts;
using ReportService.Services;
using SOA.Shared.Json;

namespace ReportService.Controllers;

/// <summary>
/// Bài thực hành số 6: tạo báo cáo sản phẩm / đơn hàng và xem chi tiết báo cáo theo id.
/// </summary>
[ApiController]
[Route("reports")]
[Authorize]
[Produces("application/json")]
public sealed class Bth6ReportsController(ReportAppService reports) : ControllerBase
{
    /// <summary>
    /// POST /reports/orders - tạo báo cáo đơn hàng từ danh sách
    /// { product_id, total_sold, revenue, cost }. Có thể gửi kèm order_id/customer_name/customer_email/status,
    /// hoặc chỉ gửi { order_id } để dịch vụ tự tính từ OrderService + giá vốn đã nhập.
    /// </summary>
    [HttpPost("orders")]
    [ProducesResponseType(typeof(StoredReportResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<StoredReportResponse>> CreateOrderReport(
        [FromBody] JsonElement body, CancellationToken ct) => await CreateAsync("orders", body, ct);

    /// <summary>POST /reports/products - tạo báo cáo sản phẩm từ danh sách { product_id, total_sold, revenue, cost }.</summary>
    [HttpPost("products")]
    [ProducesResponseType(typeof(StoredReportResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<StoredReportResponse>> CreateProductReport(
        [FromBody] JsonElement body, CancellationToken ct) => await CreateAsync("products", body, ct);

    /// <summary>GET /reports/orders/{id} - xem chi tiết một báo cáo đơn hàng đã tạo.</summary>
    [HttpGet("orders/{id:int}")]
    [ProducesResponseType(typeof(StoredReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<ActionResult<StoredReportResponse>> GetOrderReport(int id, CancellationToken ct) => GetByIdAsync(id, ct);

    /// <summary>GET /reports/products/{id} - xem chi tiết một báo cáo sản phẩm đã tạo.</summary>
    [HttpGet("products/{id:int}")]
    [ProducesResponseType(typeof(StoredReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<ActionResult<StoredReportResponse>> GetProductReport(int id, CancellationToken ct) => GetByIdAsync(id, ct);

    private async Task<ActionResult<StoredReportResponse>> CreateAsync(
        string reportType, JsonElement body, CancellationToken ct)
    {
        var (request, parseError) = Parse(body);
        if (parseError is not null) return BadRequest(new { message = parseError });

        var header = Request.Headers.Authorization.ToString();
        var token = header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header[7..].Trim() : string.Empty;

        try
        {
            var created = await reports.CreateBth6ReportAsync(reportType, request, token, ct);
            return StatusCode(StatusCodes.Status201Created, created);
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (SourceServiceException ex) { return StatusCode(StatusCodes.Status502BadGateway, new { message = ex.Message }); }
    }

    private async Task<ActionResult<StoredReportResponse>> GetByIdAsync(int id, CancellationToken ct)
    {
        var report = await reports.GetBth6ReportByIdAsync(id, ct);
        return report is null
            ? NotFound(new { message = $"Không tìm thấy báo cáo có id = {id}." })
            : Ok(report);
    }

    private static (CreateReportRequest Request, string? Error) Parse(JsonElement body)
    {
        var normalized = SnakeCaseJson.Normalize(body);
        if (normalized.ValueKind == JsonValueKind.Array)
            return (new CreateReportRequest
            {
                Lines = SnakeCaseJson.Deserialize<List<ReportLineRequest>>(normalized) ?? []
            }, null);

        if (normalized.ValueKind != JsonValueKind.Object)
            return (null!, "Nội dung request không hợp lệ.");

        var request = SnakeCaseJson.Deserialize<CreateReportRequest>(normalized) ?? new CreateReportRequest();
        if (request.Lines.Count == 0 && normalized.TryGetProperty("items", out var itemsProp))
            request.Lines = SnakeCaseJson.Deserialize<List<ReportLineRequest>>(itemsProp) ?? [];
        if (request.Lines.Count == 0 && normalized.TryGetProperty("productId", out _))
            request.Lines = [SnakeCaseJson.Deserialize<ReportLineRequest>(normalized) ?? new ReportLineRequest()];

        return (request, null);
    }
}
