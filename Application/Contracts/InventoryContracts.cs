using System.ComponentModel.DataAnnotations;
using BugProject.Domain;

namespace BugProject.Application.Contracts;

public sealed class StockAdjustmentRequest : VersionRequest
{
    [Range(-1000000, 1000000)] public int QuantityDelta { get; set; }
    [Required, StringLength(500)] public string Reason { get; set; } = string.Empty;
}

public sealed record StockMovementResponse(Guid Id, Guid ProductId, Guid? OrderId, StockMovementType Type,
    int OnHandDelta, int ReservedDelta, int ResultingOnHand, int ResultingReserved,
    string Reason, DateTimeOffset OccurredAt);

public sealed record LowStockResponse(Guid ProductId, string Sku, string Name,
    int AvailableQuantity, int ReorderLevel);

public sealed record InventorySummaryResponse(int ActiveProducts, long OnHandUnits,
    long ReservedUnits, decimal InventoryValue, int LowStockProducts);

public sealed record SalesSummaryResponse(DateTimeOffset From, DateTimeOffset To,
    int ShippedOrders, decimal Subtotal, decimal DiscountAmount, decimal TaxAmount, decimal Revenue);
