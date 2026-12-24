using Microsoft.EntityFrameworkCore;
using OrderService.Contracts;
using OrderService.Data;
using OrderService.Models;

namespace OrderService.Services;

public sealed class ProductServiceUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);

public sealed class OrderAppService(
    OrderDbContext db,
    IProductCatalogClient catalog,
    ILogger<OrderAppService> logger)
{
    public async Task<IReadOnlyList<OrderResponse>> GetAllAsync(CancellationToken ct) =>
        (await db.Orders.AsNoTracking().Include(order => order.Items).OrderByDescending(order => order.CreatedAt)
            .ToListAsync(ct)).Select(ToResponse).ToList();

    public async Task<OrderResponse?> GetByIdAsync(int id, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking().Include(item => item.Items).FirstOrDefaultAsync(item => item.Id == id, ct);
        return order is null ? null : ToResponse(order);
    }

    public async Task<(OrderResponse? Order, string? Error)> CreateAsync(
        CreateOrderRequest request, string? bearerToken, CancellationToken ct)
    {
        // Merge duplicate product lines so stock is checked against the total requested quantity.
        var quantities = request.Items.GroupBy(item => item.ProductId)
            .Select(group => new
            {
                ProductId = group.Key,
                Quantity = group.Sum(item => item.Quantity),
                UnitPrice = group.First().UnitPrice
            }).ToList();
        var items = new List<OrderItem>();

        foreach (var requested in quantities)
        {
            var (product, error) = await LoadAndValidateAsync(requested.ProductId, requested.Quantity, bearerToken, ct);
            if (error is not null) return (null, error);

            var unitPrice = requested.UnitPrice ?? product!.Price;
            items.Add(BuildItem(product!, requested.Quantity, unitPrice));
        }

        var now = DateTime.UtcNow;
        var order = new Order
        {
            CustomerName = request.CustomerName.Trim(),
            CustomerEmail = string.IsNullOrWhiteSpace(request.CustomerEmail) ? null : request.CustomerEmail.Trim(),
            Status = OrderStatuses.Pending,
            Items = items,
            TotalAmount = items.Sum(item => item.LineTotal),
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Đã tạo đơn hàng Id={OrderId} cho {CustomerName}", order.Id, order.CustomerName);
        return (ToResponse(order), null);
    }

    /// <summary>
    /// Bài thực hành số 6: thêm sản phẩm vào đơn đã tồn tại (POST /order_items).
    /// Kiểm tra sản phẩm/tồn kho qua ProductService, lưu giá tại thời điểm đặt hàng
    /// và tính lại tổng tiền đơn hàng. Không trừ tồn kho ở đây - client gọi PUT /products/{id}
    /// (hoặc POST /products/{id}/decrease-stock) ở bước tiếp theo của quy trình.
    /// </summary>
    public async Task<(OrderResponse? Order, string? Error)> AddItemsAsync(
        int orderId, IReadOnlyList<AddOrderItemRequest> requestedItems, string? bearerToken, CancellationToken ct)
    {
        var order = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == orderId, ct);
        if (order is null) return (null, $"Không tìm thấy đơn hàng id={orderId}.");

        var merged = requestedItems.GroupBy(item => item.ProductId)
            .Select(group => new
            {
                ProductId = group.Key,
                Quantity = group.Sum(item => item.Quantity),
                UnitPrice = group.First().UnitPrice
            }).ToList();

        foreach (var requested in merged)
        {
            var alreadyOrdered = order.Items.Where(i => i.ProductId == requested.ProductId).Sum(i => i.Quantity);
            var (product, error) = await LoadAndValidateAsync(
                requested.ProductId, alreadyOrdered + requested.Quantity, bearerToken, ct);
            if (error is not null) return (null, error);

            var unitPrice = requested.UnitPrice ?? product!.Price;
            order.Items.Add(BuildItem(product!, requested.Quantity, unitPrice));
        }

        order.TotalAmount = order.Items.Sum(item => item.LineTotal);
        order.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Đã thêm {Count} dòng sản phẩm vào đơn hàng Id={OrderId}", merged.Count, orderId);
        return (ToResponse(order), null);
    }

    public async Task<(OrderResponse? Order, string? Error)> UpdateStatusAsync(
        int id, string status, CancellationToken ct)
    {
        var order = await db.Orders.Include(item => item.Items).FirstOrDefaultAsync(item => item.Id == id, ct);
        if (order is null) return (null, $"Không tìm thấy đơn hàng id={id}.");

        var canonical = OrderStatuses.All.First(value => value.Equals(status, StringComparison.OrdinalIgnoreCase));
        if (OrderStatuses.Sales.Contains(canonical) && order.Items.Count == 0)
            return (null, "Đơn hàng phải có ít nhất một sản phẩm trước khi chuyển sang trạng thái thanh toán/hoàn thành.");

        order.Status = canonical;
        order.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Cập nhật trạng thái đơn hàng Id={OrderId}, Status={Status}", id, order.Status);
        return (ToResponse(order), null);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        var order = await db.Orders.FirstOrDefaultAsync(item => item.Id == id, ct);
        if (order is null) return false;
        db.Orders.Remove(order);
        await db.SaveChangesAsync(ct);
        return true;
    }

    private async Task<(ProductSnapshot? Product, string? Error)> LoadAndValidateAsync(
        int productId, int totalQuantity, string? bearerToken, CancellationToken ct)
    {
        ProductSnapshot? product;
        try
        {
            product = await catalog.GetProductAsync(productId, bearerToken, ct);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Không thể gọi ProductService khi tạo đơn hàng.");
            throw new ProductServiceUnavailableException("Không thể kết nối ProductService để kiểm tra sản phẩm.", ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new ProductServiceUnavailableException("ProductService phản hồi quá thời gian cho phép.", ex);
        }

        if (product is null) return (null, $"Không tìm thấy sản phẩm id={productId}.");
        if (product.Quantity < totalQuantity)
            return (null, $"Sản phẩm '{product.Name}' (id={product.Id}) chỉ còn {product.Quantity}, không đủ số lượng {totalQuantity}.");
        return (product, null);
    }

    private static OrderItem BuildItem(ProductSnapshot product, int quantity, decimal unitPrice) => new()
    {
        ProductId = product.Id,
        ProductName = product.Name,
        UnitPrice = unitPrice,
        Quantity = quantity,
        LineTotal = decimal.Round(unitPrice * quantity, 2, MidpointRounding.AwayFromZero)
    };

    private static OrderResponse ToResponse(Order order) => new(
        order.Id,
        order.CustomerName,
        order.CustomerEmail,
        order.Status,
        order.TotalAmount,
        DateTime.SpecifyKind(order.CreatedAt, DateTimeKind.Utc),
        DateTime.SpecifyKind(order.UpdatedAt, DateTimeKind.Utc),
        order.Items.OrderBy(item => item.Id).Select(item => new OrderItemResponse(
            item.ProductId, item.ProductName, item.UnitPrice, item.Quantity, item.LineTotal)).ToList());
}
