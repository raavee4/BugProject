using BugProject.Application.Contracts;
using BugProject.Domain;

namespace BugProject.Application;

public interface ICategoryRepository
{
    Task<Category?> GetAsync(Guid id, CancellationToken ct);
    Task<(IReadOnlyList<Category> Items, int Count)> ListAsync(PageQuery query, CancellationToken ct);
    Task<bool> NameExistsAsync(string normalizedName, Guid? exceptId, CancellationToken ct);
    Task<bool> HasProductsAsync(Guid id, CancellationToken ct);
    void Add(Category category);
    void Remove(Category category);
}

public interface ICustomerRepository
{
    Task<Customer?> GetAsync(Guid id, CancellationToken ct);
    Task<(IReadOnlyList<Customer> Items, int Count)> ListAsync(PageQuery query, CancellationToken ct);
    Task<bool> EmailExistsAsync(string normalizedEmail, Guid? exceptId, CancellationToken ct);
    Task<bool> HasOrdersAsync(Guid id, CancellationToken ct);
    void Add(Customer customer);
    void Remove(Customer customer);
}

public interface IProductRepository
{
    Task<Product?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Product>> GetManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
    Task<(IReadOnlyList<Product> Items, int Count)> ListAsync(PageQuery query, Guid? categoryId,
        bool? isActive, CancellationToken ct);
    Task<bool> SkuExistsAsync(string sku, Guid? exceptId, CancellationToken ct);
    Task<bool> HasHistoryAsync(Guid id, CancellationToken ct);
    Task<(IReadOnlyList<StockMovement> Items, int Count)> MovementsAsync(Guid productId, PageQuery query, CancellationToken ct);
    void Add(Product product);
    void Remove(Product product);
    void AddMovement(StockMovement movement);
}

public interface IOrderRepository
{
    Task<Order?> GetAsync(Guid id, CancellationToken ct);
    Task<(IReadOnlyList<Order> Items, int Count)> ListAsync(PageQuery query, Guid? customerId,
        OrderStatus? status, CancellationToken ct);
    void Add(Order order);
    void Remove(Order order);
    void ReplaceItems(Order order, IReadOnlyList<OrderItem> items);
}

public interface IReportRepository
{
    Task<InventorySummaryResponse> InventorySummaryAsync(CancellationToken ct);
    Task<(IReadOnlyList<LowStockResponse> Items, int Count)> LowStockAsync(PageQuery query, CancellationToken ct);
    Task<SalesSummaryResponse> SalesAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct);
    Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct);
}
