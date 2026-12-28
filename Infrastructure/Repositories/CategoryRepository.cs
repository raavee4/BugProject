using BugProject.Application;
using BugProject.Domain;
using BugProject.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BugProject.Infrastructure.Repositories;

public sealed class CategoryRepository(StockFlowDbContext db) : ICategoryRepository
{
    public Task<Category?> GetAsync(Guid id, CancellationToken ct) => db.Categories.SingleOrDefaultAsync(value => value.Id == id, ct);

    public async Task<(IReadOnlyList<Category> Items, int Count)> ListAsync(PageQuery query, CancellationToken ct)
    {
        var source = db.Categories.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
            source = source.Where(value => value.Name.Contains(query.Search.Trim()));
        var count = await source.CountAsync(ct);
        var items = await source.OrderBy(value => value.Name).ThenBy(value => value.Id)
            .Skip(query.Offset).Take(query.PageSize).ToListAsync(ct);
        return (items, count);
    }

    public Task<bool> NameExistsAsync(string normalizedName, Guid? exceptId, CancellationToken ct) =>
        db.Categories.AnyAsync(value => value.NormalizedName == normalizedName && value.Id != exceptId, ct);
    public Task<bool> HasProductsAsync(Guid id, CancellationToken ct) => db.Products.AnyAsync(value => value.CategoryId == id, ct);
    public void Add(Category category) => db.Categories.Add(category);
    public void Remove(Category category) => db.Categories.Remove(category);
}
