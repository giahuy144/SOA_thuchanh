using System.ComponentModel.DataAnnotations;

namespace OrderService.Contracts;

public sealed class CreateOrderRequest
{
    [Required, StringLength(255, MinimumLength = 1)]
    public string CustomerName { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Email khách hàng không hợp lệ.")]
    [StringLength(255)]
    public string? CustomerEmail { get; set; }

    // Bài 6 cho phép tạo đơn trước (customer_name, customer_email) rồi gọi
    // POST /order_items để thêm từng sản phẩm; bài 4 vẫn gửi đủ items như cũ.
    public List<CreateOrderItemRequest> Items { get; set; } = [];
}

public sealed class CreateOrderItemRequest
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Range(1, 100000, ErrorMessage = "Số lượng đặt phải lớn hơn 0.")]
    public int Quantity { get; set; }

    /// <summary>Giá sản phẩm tại thời điểm đặt hàng (bài 6); nếu bỏ trống sẽ lấy giá hiện tại từ ProductService.</summary>
    [Range(0, 99999999.99)]
    public decimal? UnitPrice { get; set; }
}

/// <summary>Một dòng sản phẩm thêm vào đơn (POST /order_items).</summary>
public sealed class AddOrderItemRequest
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Range(1, 100000, ErrorMessage = "Số lượng đặt phải lớn hơn 0.")]
    public int Quantity { get; set; }

    [Range(0, 99999999.99)]
    public decimal? UnitPrice { get; set; }
}

/// <summary>
/// Thân request POST /order_items: chấp nhận { order_id, items: [...] },
/// { order_id, product_id, quantity, unit_price } hoặc mảng [{ product_id, ... }]
/// (khi đó order_id lấy từ route POST /orders/{id}/order_items hoặc query).
/// </summary>
public sealed class AddOrderItemsRequest
{
    public int? OrderId { get; set; }
    public List<AddOrderItemRequest> Items { get; set; } = [];
}

public sealed class UpdateOrderStatusRequest
{
    [Required]
    public string Status { get; set; } = string.Empty;
}

public sealed record OrderItemResponse(int ProductId, string ProductName, decimal UnitPrice, int Quantity, decimal LineTotal);

public sealed record OrderResponse(
    int Id,
    string CustomerName,
    string? CustomerEmail,
    string Status,
    decimal TotalAmount,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<OrderItemResponse> Items);
