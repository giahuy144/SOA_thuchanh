using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReportService.Contracts;
using ReportService.Services;

namespace ReportService.Controllers;

[ApiController]
[Route("reports")]
[Authorize]
[Produces("application/json")]
public sealed class ReportsController(ReportAppService reports) : ControllerBase
{
    /// <summary>
    /// Thống kê sản phẩm. Nếu đã có báo cáo bài 6 (tạo qua POST /reports/products)
    /// thì trả về danh sách báo cáo đã lưu; dùng ?live=true để tính trực tiếp từ dịch vụ nguồn (bài 5).
    /// </summary>
    [HttpGet("products")]
    [ProducesResponseType(typeof(ProductReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(StoredReportListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<object>> GetProducts(
        [FromQuery] ReportQuery query, [FromQuery] bool live = false, CancellationToken ct = default)
    {
        try
        {
            if (!live)
            {
                var stored = await reports.GetBth6ReportsAsync("products", ct);
                if (stored.Count > 0) return Ok(stored);
            }
            return Ok(await reports.GetProductsAsync(GetToken(), query, ct));
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (SourceServiceException ex) { return StatusCode(StatusCodes.Status502BadGateway, new { message = ex.Message }); }
    }

    /// <summary>
    /// Thống kê đơn hàng. Nếu đã có báo cáo bài 6 (tạo qua POST /reports/orders)
    /// thì trả về danh sách báo cáo đã lưu; dùng ?live=true để tính trực tiếp từ dịch vụ nguồn (bài 5).
    /// </summary>
    [HttpGet("orders")]
    [ProducesResponseType(typeof(OrderReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(StoredReportListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<object>> GetOrders(
        [FromQuery] ReportQuery query, [FromQuery] bool live = false, CancellationToken ct = default)
    {
        try
        {
            if (!live)
            {
                var stored = await reports.GetBth6ReportsAsync("orders", ct);
                if (stored.Count > 0) return Ok(stored);
            }
            return Ok(await reports.GetOrdersAsync(GetToken(), query, ct));
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (SourceServiceException ex) { return StatusCode(StatusCodes.Status502BadGateway, new { message = ex.Message }); }
    }

    [HttpPost("products/snapshot")]
    public async Task<ActionResult<SavedReportResponse>> SaveProductSnapshot([FromQuery] ReportQuery query, CancellationToken ct)
    {
        try
        {
            var report = await reports.GetProductsAsync(GetToken(), query, ct);
            return Ok(await reports.SaveProductReportAsync(report, ct));
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (SourceServiceException ex) { return StatusCode(StatusCodes.Status502BadGateway, new { message = ex.Message }); }
    }

    [HttpPost("orders/snapshot")]
    public async Task<ActionResult<SavedReportResponse>> SaveOrderSnapshot([FromQuery] ReportQuery query, CancellationToken ct)
    {
        try
        {
            var report = await reports.GetOrdersAsync(GetToken(), query, ct);
            return Ok(await reports.SaveOrderReportAsync(report, ct));
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (SourceServiceException ex) { return StatusCode(StatusCodes.Status502BadGateway, new { message = ex.Message }); }
    }

    [HttpGet("snapshots")]
    public async Task<ActionResult<IReadOnlyList<SavedReportResponse>>> GetSnapshots(CancellationToken ct) =>
        Ok(await reports.GetSavedReportsAsync(ct));

    private string GetToken()
    {
        var header = Request.Headers.Authorization.ToString();
        return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header[7..].Trim() : string.Empty;
    }
}
