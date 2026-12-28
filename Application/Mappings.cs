using BugProject.Application.Contracts;
using BugProject.Domain;

namespace BugProject.Application;

public static class Mappings
{
    public static CategoryResponse ToResponse(this Category value) => new(value.Id, value.Name,
        value.Description, value.Version, value.CreatedAt, value.UpdatedAt);

    public static CustomerResponse ToResponse(this Customer value) => new(value.Id, value.Name,
        value.Email, value.Phone, value.ShippingAddress, value.IsActive,
        value.Version, value.CreatedAt, value.UpdatedAt);

    public static ProductResponse ToResponse(this Product value) => new(value.Id, value.Sku,
        value.Name, value.Description, value.CategoryId, value.Category.Name, value.UnitPrice,
        value.QuantityOnHand, value.ReservedQuantity, value.AvailableQuantity, value.ReorderLevel,
        value.IsActive, value.Version, value.CreatedAt, value.UpdatedAt);

    public static OrderResponse ToResponse(this Order value) => new(value.Id, value.Number,
        value.CustomerId, value.CustomerName, value.ShippingAddress, value.Status,
        value.DiscountPercent, value.TaxPercent, value.Subtotal, value.DiscountAmount, value.TaxAmount,
        value.Total, value.Notes, value.CancellationReason, value.ConfirmedAt, value.ShippedAt,
        value.CancelledAt, value.Version, value.CreatedAt, value.UpdatedAt,
        value.Items.OrderBy(item => item.ProductSku).Select(item => new OrderItemResponse(item.Id,
            item.ProductId, item.ProductSku, item.ProductName, item.Quantity, item.UnitPrice, item.LineTotal)).ToList());

    public static StockMovementResponse ToResponse(this StockMovement value) => new(value.Id,
        value.ProductId, value.OrderId, value.Type, value.OnHandDelta, value.ReservedDelta,
        value.ResultingOnHand, value.ResultingReserved, value.Reason, value.OccurredAt);
}
