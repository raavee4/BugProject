using System.ComponentModel.DataAnnotations;
using BugProject.Domain;

namespace BugProject.Application.Contracts;

public sealed class OrderLineRequest
{
    public Guid ProductId { get; set; }
    [Range(1, 10000)] public int Quantity { get; set; }
}

public class OrderWriteRequest
{
    public Guid CustomerId { get; set; }
    [StringLength(500)] public string? ShippingAddress { get; set; }
    [Range(typeof(decimal), "0", "50")] public decimal DiscountPercent { get; set; }
    [Range(typeof(decimal), "0", "30")] public decimal TaxPercent { get; set; }
    [StringLength(2000)] public string? Notes { get; set; }
    [Required, MinLength(1), MaxLength(100)] public List<OrderLineRequest> Items { get; set; } = [];
}

public sealed class OrderUpdateRequest : OrderWriteRequest
{
    public Guid Version { get; set; }
}

public class VersionRequest
{
    public Guid Version { get; set; }
}

public sealed class CancelOrderRequest : VersionRequest
{
    [Required, StringLength(500)] public string Reason { get; set; } = string.Empty;
}

public sealed record OrderItemResponse(Guid Id, Guid ProductId, string ProductSku,
    string ProductName, int Quantity, decimal UnitPrice, decimal LineTotal);

public sealed record OrderResponse(Guid Id, string Number, Guid CustomerId, string CustomerName,
    string ShippingAddress, OrderStatus Status, decimal DiscountPercent, decimal TaxPercent,
    decimal Subtotal, decimal DiscountAmount, decimal TaxAmount, decimal Total, string? Notes,
    string? CancellationReason, DateTimeOffset? ConfirmedAt, DateTimeOffset? ShippedAt,
    DateTimeOffset? CancelledAt, Guid Version, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    IReadOnlyList<OrderItemResponse> Items);
