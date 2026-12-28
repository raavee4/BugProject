using BugProject.Application;
using BugProject.Domain;
using BugProject.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BugProject.Infrastructure.Repositories;

public sealed class CustomerRepository(StockFlowDbContext db) : ICustomerRepository
{
    public Task<Customer?> GetAsync(Guid id, CancellationToken ct) => db.Customers.SingleOrDefaultAsync(value => value.Id == id, ct);

    public async Task<(IReadOnlyList<Customer> Items, int Count)> ListAsync(PageQuery query, CancellationToken ct)
    {
        var source = db.Customers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            source = source.Where(value => value.Name.Contains(search) || value.Email.Contains(search));
        }
        var count = await source.CountAsync(ct);
        var items = await source.OrderBy(value => value.Name).ThenBy(value => value.Id)
            .Skip(query.Offset).Take(query.PageSize).ToListAsync(ct);
        return (items, count);
    }

    public Task<bool> EmailExistsAsync(string normalizedEmail, Guid? exceptId, CancellationToken ct) =>
        db.Customers.AnyAsync(value => value.NormalizedEmail == normalizedEmail && value.Id != exceptId, ct);
    public Task<bool> HasOrdersAsync(Guid id, CancellationToken ct) => db.Orders.AnyAsync(value => value.CustomerId == id, ct);
    public void Add(Customer customer) => db.Customers.Add(customer);
    public void Remove(Customer customer) => db.Customers.Remove(customer);
}
