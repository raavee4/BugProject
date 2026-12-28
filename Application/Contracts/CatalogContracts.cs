using System.ComponentModel.DataAnnotations;

namespace BugProject.Application.Contracts;

public class CategoryWriteRequest
{
    [Required, StringLength(100)] public string Name { get; set; } = string.Empty;
    [StringLength(500)] public string? Description { get; set; }
}

public sealed class CategoryUpdateRequest : CategoryWriteRequest
{
    public Guid Version { get; set; }
}

public sealed record CategoryResponse(Guid Id, string Name, string? Description, Guid Version,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public class ProductWriteRequest
{
    [Required, StringLength(40), RegularExpression(@"^[A-Za-z0-9][A-Za-z0-9_-]*$")]
    public string Sku { get; set; } = string.Empty;
    [Required, StringLength(150)] public string Name { get; set; } = string.Empty;
    [StringLength(2000)] public string? Description { get; set; }
    public Guid CategoryId { get; set; }
    [Range(typeof(decimal), "0.01", "1000000")] public decimal UnitPrice { get; set; }
    [Range(0, 1000000)] public int ReorderLevel { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class ProductUpdateRequest : ProductWriteRequest
{
    public Guid Version { get; set; }
}

public sealed record ProductResponse(Guid Id, string Sku, string Name, string? Description,
    Guid CategoryId, string CategoryName, decimal UnitPrice, int QuantityOnHand,
    int ReservedQuantity, int AvailableQuantity, int ReorderLevel, bool IsActive, Guid Version,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
