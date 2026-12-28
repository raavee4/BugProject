using BugProject.Application;
using BugProject.Domain;
using BugProject.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BugProject.Infrastructure.Repositories;

public sealed class OrderRepository(StockFlowDbContext db) : IOrderRepository
{
    public Task<Order?> GetAsync(Guid id, CancellationToken ct) => db.Orders.Include(value => value.Items)
        .SingleOrDefaultAsync(value => value.Id == id, ct);

    public async Task<(IReadOnlyList<Order> Items, int Count)> ListAsync(PageQuery query,
        Guid? customerId, OrderStatus? status, CancellationToken ct)
    {
        var source = db.Orders.AsNoTracking();
        if (customerId.HasValue && !status.HasValue) source = source.Where(value => value.CustomerId == customerId.Value);
        if (status.HasValue) source = source.Where(value => value.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            source = source.Where(value => value.Number.Contains(search) || value.CustomerName.Contains(search));
        }
        var count = await source.CountAsync(ct);
        var items = await source.OrderByDescending(value => value.CreatedAt).ThenBy(value => value.Id)
            .Skip(query.Offset).Take(query.PageSize).Include(value => value.Items).AsSplitQuery().ToListAsync(ct);
        return (items, count);
    }

    public void Add(Order order) => db.Orders.Add(order);
    public void Remove(Order order) => db.Orders.Remove(order);

    public void ReplaceItems(Order order, IReadOnlyList<OrderItem> items)
    {
        var requested = items.ToDictionary(value => value.ProductId);
        foreach (var existing in order.Items.ToList())
        {
            if (!requested.Remove(existing.ProductId, out var replacement))
            {
                continue;
            }
            existing.ProductSku = replacement.ProductSku;
            existing.ProductName = replacement.ProductName;
            existing.UnitPrice = replacement.UnitPrice;
            existing.LineTotal = replacement.LineTotal;
        }
        foreach (var item in requested.Values) order.Items.Add(item);
    }
}
