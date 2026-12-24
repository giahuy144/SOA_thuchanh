using ProductService.Contracts;

namespace ProductService.Services;

/// <summary>Kết quả trừ tồn kho: Product = null khi không tìm thấy sản phẩm.</summary>
public sealed record DecreaseStockResult(ProductResponse Product, bool InsufficientStock, int Available);

/// <summary>
/// Nghiệp vụ quản lý sản phẩm. Controller chỉ lo HTTP, mọi xử lý nằm ở đây.
/// </summary>
public interface IProductService
{
    Task<IReadOnlyList<ProductResponse>> GetAllAsync(CancellationToken ct = default);

    Task<ProductResponse?> GetByIdAsync(int id, CancellationToken ct = default);

    Task<ProductResponse> CreateAsync(ProductRequest request, CancellationToken ct = default);

    /// <summary>Trả về null nếu không tìm thấy sản phẩm.</summary>
    Task<ProductResponse?> UpdateAsync(int id, UpdateProductRequest request, CancellationToken ct = default);

    /// <summary>
    /// Trừ tồn kho nguyên tử. Trả về null nếu không tìm thấy sản phẩm,
    /// hoặc InsufficientStock nếu tồn kho không đủ.
    /// </summary>
    Task<DecreaseStockResult?> DecreaseStockAsync(int id, int quantity, CancellationToken ct = default);

    /// <summary>Trả về false nếu không tìm thấy sản phẩm.</summary>
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}
