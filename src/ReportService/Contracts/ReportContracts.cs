using System.ComponentModel.DataAnnotations;

namespace ReportService.Contracts;

public sealed class SetProductCostRequest
{
    [Range(0, 99999999.99)]
    public decimal UnitCost { get; set; }
}

public sealed class ReportQuery
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}

public sealed record ProductReportRow(
    int ProductId,
    string ProductName,
    int StockOnHand,
    decimal UnitSalePrice,
    decimal? UnitCost,
    int UnitsSold,
    decimal Revenue,
    decimal CostOfGoodsSold,
    decimal? Profit);

public sealed record OrderReportRow(
    int OrderId,
    string CustomerName,
    string Status,
    DateTime CreatedAt,
    int TotalUnits,
    decimal Revenue,
    decimal CostOfGoodsSold,
    decimal? Profit);

public sealed record ReportSummary(
    DateTime GeneratedAt,
    DateTime? From,
    DateTime? To,
    int ProductCount,
    int TotalStockOnHand,
    int UnitsSold,
    decimal Revenue,
    decimal CostOfGoodsSold,
    decimal? Profit,
    int ProductsMissingCost,
    string SalesStatusRule);

public sealed record ProductReportResponse(ReportSummary Summary, IReadOnlyList<ProductReportRow> Products);

public sealed record OrderReportResponse(ReportSummary Summary, IReadOnlyList<OrderReportRow> Orders);

public sealed record SavedReportResponse(int Id, string ReportType, DateTime GeneratedAt, object Report);

// ---------------------------------------------------------------------------
// Bài thực hành số 6: POST /reports/orders, POST /reports/products và thống kê
// ---------------------------------------------------------------------------

/// <summary>Một dòng báo cáo theo đề bài: { product_id, total_sold, revenue, cost }.</summary>
public sealed class ReportLineRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "product_id phải lớn hơn 0.")]
    public int ProductId { get; set; }

    [StringLength(255)]
    public string? ProductName { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "total_sold không được âm.")]
    public int TotalSold { get; set; }

    [Range(0, 99999999.99, ErrorMessage = "revenue không được âm.")]
    public decimal Revenue { get; set; }

    [Range(0, 99999999.99, ErrorMessage = "cost không được âm.")]
    public decimal Cost { get; set; }
}

public sealed class CreateReportRequest
{
    public int? OrderId { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerEmail { get; set; }
    public string? Status { get; set; }
    public List<ReportLineRequest> Lines { get; set; } = [];
}

public sealed record ReportLineResponse(
    int ProductId, string? ProductName, int TotalSold, decimal Revenue, decimal Cost, decimal Profit);

public sealed record StoredReportResponse(
    int Id,
    string ReportType,
    int? OrderId,
    string? CustomerName,
    string? CustomerEmail,
    string? Status,
    int TotalSold,
    decimal Revenue,
    decimal Cost,
    decimal Profit,
    DateTime CreatedAt,
    IReadOnlyList<ReportLineResponse> Lines);

public sealed record StoredReportListResponse(
    int Count,
    int TotalSold,
    decimal Revenue,
    decimal Cost,
    decimal Profit,
    DateTime GeneratedAt,
    IReadOnlyList<StoredReportResponse> Reports);
