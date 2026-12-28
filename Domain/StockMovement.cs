namespace BugProject.Domain;

public enum StockMovementType { Adjustment, Reservation, Shipment, Release }

public sealed class StockMovement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    // An order identifier is retained after an eligible order is deleted.
    public Guid? OrderId { get; set; }
    public StockMovementType Type { get; set; }
    public int OnHandDelta { get; set; }
    public int ReservedDelta { get; set; }
    public int ResultingOnHand { get; set; }
    public int ResultingReserved { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
}
