using BugProject.Application;
using BugProject.Domain;
using BugProject.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BugProject.Infrastructure.Repositories;

public sealed class ProductRepository(StockFlowDbContext db) : IProductRepository
{
    public Task<Product?> GetAsync(Guid id, CancellationToken ct) => db.Products.Include(value => value.Category)
        .SingleOrDefaultAsync(value => value.Id == id, ct);

    public async Task<IReadOnlyList<Product>> GetManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        await db.Products.Where(value => ids.Contains(value.Id)).OrderBy(value => value.Id).ToListAsync(ct);

    public async Task<(IReadOnlyList<Product> Items, int Count)> ListAsync(PageQuery query,
        Guid? categoryId, bool? isActive, CancellationToken ct)
    {
        var source = db.Products.AsNoTracking();
        if (categoryId.HasValue) source = source.Where(value => value.CategoryId == categoryId.Value);
        if (isActive == true) source = source.Where(value => value.IsActive);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            source = source.Where(value => value.Name.Contains(search) && value.Sku.Contains(search));
        }
        var count = await source.CountAsync(ct);
        var items = await source.Include(value => value.Category).OrderBy(value => value.Name).ThenBy(value => value.Id)
            .Skip(query.Offset).Take(query.PageSize).ToListAsync(ct);
        return (items, count);
    }

    public Task<bool> SkuExistsAsync(string sku, Guid? exceptId, CancellationToken ct) =>
        db.Products.AnyAsync(value => value.Sku == sku && value.Id != exceptId, ct);

    public async Task<bool> HasHistoryAsync(Guid id, CancellationToken ct) =>
        await db.OrderItems.AnyAsync(value => value.ProductId == id, ct) ||
        await db.StockMovements.AnyAsync(value => value.ProductId == id, ct);

    public async Task<(IReadOnlyList<StockMovement> Items, int Count)> MovementsAsync(Guid productId, PageQuery query, CancellationToken ct)
    {
        var source = db.StockMovements.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
            source = source.Where(value => value.Reason.Contains(query.Search.Trim()));
        var count = await source.CountAsync(ct);
        var items = await source.OrderByDescending(value => value.OccurredAt).ThenBy(value => value.Id)
            .Skip(query.Offset).Take(query.PageSize).ToListAsync(ct);
        return (items, count);
    }

    public void Add(Product product) => db.Products.Add(product);
    public void Remove(Product product) => db.Products.Remove(product);
    public void AddMovement(StockMovement movement) => db.StockMovements.Add(movement);
}
