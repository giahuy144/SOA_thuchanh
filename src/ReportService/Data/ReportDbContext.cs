using Microsoft.EntityFrameworkCore;
using ReportService.Models;

namespace ReportService.Data;

public sealed class ReportDbContext(DbContextOptions<ReportDbContext> options) : DbContext(options)
{
    public DbSet<ProductCost> ProductCosts => Set<ProductCost>();
    public DbSet<ReportSnapshot> ReportSnapshots => Set<ReportSnapshot>();
    public DbSet<StoredReport> StoredReports => Set<StoredReport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProductCost>(entity =>
        {
            entity.ToTable("product_costs");
            entity.HasKey(cost => cost.ProductId);
            entity.Property(cost => cost.ProductId).HasColumnName("product_id");
            entity.Property(cost => cost.UnitCost).HasColumnName("unit_cost").HasColumnType("decimal(10,2)");
            entity.Property(cost => cost.ProductName).HasColumnName("product_name").HasMaxLength(255).IsRequired();
            entity.Property(cost => cost.UpdatedAt).HasColumnName("updated_at").IsRequired();
        });

        modelBuilder.Entity<ReportSnapshot>(entity =>
        {
            entity.ToTable("report_snapshots");
            entity.HasKey(snapshot => snapshot.Id);
            entity.Property(snapshot => snapshot.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(snapshot => snapshot.ReportType).HasColumnName("report_type").HasMaxLength(50).IsRequired();
            entity.Property(snapshot => snapshot.GeneratedAt).HasColumnName("generated_at").IsRequired();
            entity.Property(snapshot => snapshot.PayloadJson).HasColumnName("payload_json").IsRequired();
        });

        modelBuilder.Entity<StoredReport>(entity =>
        {
            entity.ToTable("bth6_reports");
            entity.HasKey(report => report.Id);
            entity.Property(report => report.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(report => report.ReportType).HasColumnName("report_type").HasMaxLength(20).IsRequired();
            entity.Property(report => report.OrderId).HasColumnName("order_id");
            entity.Property(report => report.CustomerName).HasColumnName("customer_name").HasMaxLength(255);
            entity.Property(report => report.CustomerEmail).HasColumnName("customer_email").HasMaxLength(255);
            entity.Property(report => report.Status).HasColumnName("status").HasMaxLength(50);
            entity.Property(report => report.TotalSold).HasColumnName("total_sold");
            entity.Property(report => report.Revenue).HasColumnName("revenue").HasColumnType("decimal(14,2)");
            entity.Property(report => report.Cost).HasColumnName("cost").HasColumnType("decimal(14,2)");
            entity.Property(report => report.Profit).HasColumnName("profit").HasColumnType("decimal(14,2)");
            entity.Property(report => report.LinesJson).HasColumnName("lines_json").IsRequired();
            entity.Property(report => report.CreatedAt).HasColumnName("created_at").IsRequired();
        });
    }
}
