using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ReportService.Models;

[Table("product_costs")]
public sealed class ProductCost
{
    [Key, Column("product_id")]
    public int ProductId { get; set; }

    [Column("unit_cost", TypeName = "decimal(10,2)")]
    public decimal UnitCost { get; set; }

    [Required, MaxLength(255), Column("product_name")]
    public string ProductName { get; set; } = string.Empty;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; }
}

[Table("report_snapshots")]
public sealed class ReportSnapshot
{
    [Key, Column("id")]
    public int Id { get; set; }

    [Required, MaxLength(50), Column("report_type")]
    public string ReportType { get; set; } = string.Empty;

    [Column("generated_at")]
    public DateTime GeneratedAt { get; set; }

    [Required, Column("payload_json")]
    public string PayloadJson { get; set; } = string.Empty;
}

/// <summary>
/// Bài thực hành số 6: báo cáo sản phẩm / đơn hàng do client gửi lên qua
/// POST /reports/products và POST /reports/orders, lưu trong DB riêng của ReportService.
/// </summary>
[Table("bth6_reports")]
public sealed class StoredReport
{
    [Key, Column("id")]
    public int Id { get; set; }

    [Required, MaxLength(20), Column("report_type")]
    public string ReportType { get; set; } = string.Empty;

    [Column("order_id")]
    public int? OrderId { get; set; }

    [MaxLength(255), Column("customer_name")]
    public string? CustomerName { get; set; }

    [MaxLength(255), Column("customer_email")]
    public string? CustomerEmail { get; set; }

    [MaxLength(50), Column("status")]
    public string? Status { get; set; }

    [Column("total_sold")]
    public int TotalSold { get; set; }

    [Column("revenue", TypeName = "decimal(14,2)")]
    public decimal Revenue { get; set; }

    [Column("cost", TypeName = "decimal(14,2)")]
    public decimal Cost { get; set; }

    [Column("profit", TypeName = "decimal(14,2)")]
    public decimal Profit { get; set; }

    [Required, Column("lines_json")]
    public string LinesJson { get; set; } = "[]";

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }
}
