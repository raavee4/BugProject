using BugProject.Application;
using BugProject.Application.Contracts;
using BugProject.Domain;
using BugProject.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BugProject.Infrastructure.Repositories;

public sealed class ReportRepository(StockFlowDbContext db) : IReportRepository
{
    public async Task<InventorySummaryResponse> InventorySummaryAsync(CancellationToken ct)
    {
        var result = await db.Products.AsNoTracking().Where(value => value.IsActive).GroupBy(value => 1)
            .Select(group => new InventorySummaryResponse(group.Count(), group.Sum(value => (long)value.QuantityOnHand),
                group.Sum(value => (long)value.ReservedQuantity), group.Sum(value => value.UnitPrice * (value.QuantityOnHand - value.ReservedQuantity)),
                group.Count(value => value.QuantityOnHand - value.ReservedQuantity <= value.ReorderLevel))).SingleOrDefaultAsync(ct);
        return result ?? new InventorySummaryResponse(0, 0, 0, 0, 0);
    }

    public async Task<(IReadOnlyList<LowStockResponse> Items, int Count)> LowStockAsync(PageQuery query, CancellationToken ct)
    {
        var source = db.Products.AsNoTracking().Where(value => value.IsActive &&
            value.QuantityOnHand - value.ReservedQuantity < value.ReorderLevel);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            source = source.Where(value => value.Name.Contains(search) || value.Sku.Contains(search));
        }
        var count = await source.CountAsync(ct);
        var items = await source.OrderBy(value => value.QuantityOnHand - value.ReservedQuantity).ThenBy(value => value.Id)
            .Skip(query.Offset).Take(query.PageSize).Select(value => new LowStockResponse(value.Id, value.Sku,
                value.Name, value.QuantityOnHand - value.ReservedQuantity, value.ReorderLevel)).ToListAsync(ct);
        return (items, count);
    }

    public async Task<SalesSummaryResponse> SalesAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var result = await db.Orders.AsNoTracking().Where(value => value.Status == OrderStatus.Shipped &&
            value.ShippedAt >= from && value.ShippedAt < to).GroupBy(value => 1)
            .Select(group => new SalesSummaryResponse(from, to, group.Count(), group.Sum(value => value.Subtotal),
                group.Sum(value => value.DiscountAmount), group.Sum(value => value.TaxAmount),
                group.Sum(value => value.Items.Sum(item => item.Product.UnitPrice * item.Quantity) - value.DiscountAmount + value.TaxAmount)))
            .SingleOrDefaultAsync(ct);
        return result ?? new SalesSummaryResponse(from, to, 0, 0, 0, 0, 0);
    }
}
