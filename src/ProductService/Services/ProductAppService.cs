using Microsoft.EntityFrameworkCore;
using ProductService.Contracts;
using ProductService.Data;
using ProductService.Models;

namespace ProductService.Services;

public sealed class ProductAppService(ProductDbContext db, ILogger<ProductAppService> logger) : IProductService
{
    public async Task<IReadOnlyList<ProductResponse>> GetAllAsync(CancellationToken ct = default)
    {
        var products = await db.Products
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .ToListAsync(ct);

        return products.Select(ToResponse).ToList();
    }

    public async Task<ProductResponse?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var product = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
        return product is null ? null : ToResponse(product);
    }

    public async Task<ProductResponse> CreateAsync(ProductRequest request, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var product = new Product
        {
            Name = request.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Price = request.Price,
            Quantity = request.Quantity,
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Products.Add(product);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Đã tạo sản phẩm mới Id={Id}, Name={Name}", product.Id, product.Name);
        return ToResponse(product);
    }

    public async Task<ProductResponse?> UpdateAsync(int id, UpdateProductRequest request, CancellationToken ct = default)
    {
        if (request.Name is null && request.Description is null && request.Price is null && request.Quantity is null)
            throw new ArgumentException("Cần ít nhất một trường để cập nhật (name, description, price hoặc quantity).");

        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (product is null) return null;

        if (request.Name is not null) product.Name = request.Name.Trim();
        if (request.Description is not null)
            product.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        if (request.Price.HasValue) product.Price = request.Price.Value;
        if (request.Quantity.HasValue) product.Quantity = request.Quantity.Value;
        product.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);

        logger.LogInformation("Đã cập nhật sản phẩm Id={Id}", product.Id);
        return ToResponse(product);
    }

    public async Task<DecreaseStockResult?> DecreaseStockAsync(int id, int quantity, CancellationToken ct = default)
    {
        if (quantity <= 0) throw new ArgumentException("Số lượng trừ phải lớn hơn 0.");

        // SQLite không có SELECT ... FOR UPDATE; dùng transaction + điều kiện tồn kho
        // trong câu UPDATE để tránh trừ tồn kho vượt quá số lượng hiện có.
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var affected = await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE products SET quantity = quantity - {quantity}, updated_at = {DateTime.UtcNow} WHERE id = {id} AND quantity >= {quantity}", ct);

        var product = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
        await tx.CommitAsync(ct);

        if (product is null) return null;
        if (affected == 0)
            return new DecreaseStockResult(ToResponse(product), InsufficientStock: true, Available: product.Quantity);

        logger.LogInformation("Đã trừ {Quantity} tồn kho sản phẩm Id={Id}, còn lại {Remaining}", quantity, id, product.Quantity);
        return new DecreaseStockResult(ToResponse(product), InsufficientStock: false, Available: product.Quantity);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (product is null) return false;

        db.Products.Remove(product);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Đã xóa sản phẩm Id={Id}", id);
        return true;
    }

    /// <summary>
    /// SQLite lưu DateTime dạng không có Kind, nên gắn lại Utc để JSON trả về đúng chuẩn ISO-8601 có hậu tố Z.
    /// </summary>
    private static ProductResponse ToResponse(Product p) => new(
        p.Id,
        p.Name,
        p.Description,
        p.Price,
        p.Quantity,
        DateTime.SpecifyKind(p.CreatedAt, DateTimeKind.Utc),
        DateTime.SpecifyKind(p.UpdatedAt, DateTimeKind.Utc));
}
