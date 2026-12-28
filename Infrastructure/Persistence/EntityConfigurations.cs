using BugProject.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BugProject.Infrastructure.Persistence;

internal static class EntityConfiguration
{
    public static void ConfigureAudit<T>(this EntityTypeBuilder<T> builder) where T : Entity
    {
        builder.HasKey(value => value.Id);
        builder.Property(value => value.Id).ValueGeneratedNever();
        builder.Property(value => value.Version).IsConcurrencyToken();
    }
}

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ConfigureAudit();
        builder.Property(value => value.Name).HasMaxLength(100).IsRequired();
        builder.Property(value => value.NormalizedName).HasMaxLength(100).IsRequired();
        builder.Property(value => value.Description).HasMaxLength(500);
        builder.HasIndex(value => value.NormalizedName).IsUnique();
    }
}

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ConfigureAudit();
        builder.Property(value => value.Name).HasMaxLength(150).IsRequired();
        builder.Property(value => value.Email).HasMaxLength(254).IsRequired();
        builder.Property(value => value.NormalizedEmail).HasMaxLength(254).IsRequired();
        builder.Property(value => value.Phone).HasMaxLength(30);
        builder.Property(value => value.ShippingAddress).HasMaxLength(500).IsRequired();
        builder.HasIndex(value => value.NormalizedEmail).IsUnique();
    }
}

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ConfigureAudit();
        builder.Property(value => value.Sku).HasMaxLength(40).IsRequired();
        builder.Property(value => value.Name).HasMaxLength(150).IsRequired();
        builder.Property(value => value.Description).HasMaxLength(2000);
        builder.Ignore(value => value.AvailableQuantity);
        builder.HasIndex(value => value.Sku).IsUnique();
        builder.HasIndex(value => new { value.CategoryId, value.IsActive });
        builder.HasOne(value => value.Category).WithMany(value => value.Products)
            .HasForeignKey(value => value.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable("Products", table =>
        {
            table.HasCheckConstraint("CK_Products_Stock", "[QuantityOnHand] >= 0 AND [ReservedQuantity] >= 0 AND [ReservedQuantity] <= [QuantityOnHand]");
            table.HasCheckConstraint("CK_Products_Price", "[UnitPrice] > 0 AND [UnitPrice] <= 1000000");
            table.HasCheckConstraint("CK_Products_ReorderLevel", "[ReorderLevel] >= 0");
        });
    }
}

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ConfigureAudit();
        builder.Property(value => value.Number).HasMaxLength(40).IsRequired();
        builder.Property(value => value.CustomerName).HasMaxLength(150).IsRequired();
        builder.Property(value => value.ShippingAddress).HasMaxLength(500).IsRequired();
        builder.Property(value => value.Notes).HasMaxLength(2000);
        builder.Property(value => value.CancellationReason).HasMaxLength(500);
        builder.Property(value => value.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(value => value.Number).IsUnique();
        builder.HasIndex(value => new { value.CustomerId, value.Status, value.CreatedAt });
        builder.HasIndex(value => new { value.Status, value.ShippedAt });
        builder.HasOne(value => value.Customer).WithMany(value => value.Orders)
            .HasForeignKey(value => value.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable("Orders", table =>
        {
            table.HasCheckConstraint("CK_Orders_Rates", "[DiscountPercent] >= 0 AND [DiscountPercent] <= 50 AND [TaxPercent] >= 0 AND [TaxPercent] <= 30");
            table.HasCheckConstraint("CK_Orders_Totals", "[Subtotal] >= 0 AND [DiscountAmount] >= 0 AND [TaxAmount] >= 0 AND [Total] >= 0");
        });
    }
}

public sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.HasKey(value => value.Id);
        builder.Property(value => value.Id).ValueGeneratedNever();
        builder.Property(value => value.ProductSku).HasMaxLength(40).IsRequired();
        builder.Property(value => value.ProductName).HasMaxLength(150).IsRequired();
        builder.HasIndex(value => new { value.OrderId, value.ProductId }).IsUnique();
        builder.HasOne(value => value.Order).WithMany(value => value.Items)
            .HasForeignKey(value => value.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(value => value.Product).WithMany()
            .HasForeignKey(value => value.ProductId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable("OrderItems", table =>
        {
            table.HasCheckConstraint("CK_OrderItems_Quantity", "[Quantity] > 0 AND [Quantity] <= 10000");
            table.HasCheckConstraint("CK_OrderItems_Price", "[UnitPrice] > 0 AND [LineTotal] > 0");
        });
    }
}

public sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.HasKey(value => value.Id);
        builder.Property(value => value.Id).ValueGeneratedNever();
        builder.Property(value => value.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(value => value.Reason).HasMaxLength(500).IsRequired();
        builder.HasIndex(value => new { value.ProductId, value.OccurredAt });
        builder.HasOne(value => value.Product).WithMany()
            .HasForeignKey(value => value.ProductId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable("StockMovements", table => table.HasCheckConstraint("CK_StockMovements_Balance",
            "[ResultingOnHand] >= 0 AND [ResultingReserved] >= 0 AND [ResultingReserved] <= [ResultingOnHand]"));
    }
}
