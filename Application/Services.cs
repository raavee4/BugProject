using BugProject.Application.Contracts;
using BugProject.Domain;

namespace BugProject.Application;

public interface ICategoryService
{
    Task<PagedResult<CategoryResponse>> ListAsync(PageQuery query, CancellationToken ct);
    Task<CategoryResponse> GetAsync(Guid id, CancellationToken ct);
    Task<CategoryResponse> CreateAsync(CategoryWriteRequest request, CancellationToken ct);
    Task<CategoryResponse> UpdateAsync(Guid id, CategoryUpdateRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, Guid version, CancellationToken ct);
}

public interface ICustomerService
{
    Task<PagedResult<CustomerResponse>> ListAsync(PageQuery query, CancellationToken ct);
    Task<CustomerResponse> GetAsync(Guid id, CancellationToken ct);
    Task<CustomerResponse> CreateAsync(CustomerWriteRequest request, CancellationToken ct);
    Task<CustomerResponse> UpdateAsync(Guid id, CustomerUpdateRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, Guid version, CancellationToken ct);
}

public interface IProductService
{
    Task<PagedResult<ProductResponse>> ListAsync(PageQuery query, Guid? categoryId, bool? isActive, CancellationToken ct);
    Task<ProductResponse> GetAsync(Guid id, CancellationToken ct);
    Task<ProductResponse> CreateAsync(ProductWriteRequest request, CancellationToken ct);
    Task<ProductResponse> UpdateAsync(Guid id, ProductUpdateRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, Guid version, CancellationToken ct);
}

public interface IInventoryService
{
    Task<ProductResponse> AdjustAsync(Guid productId, StockAdjustmentRequest request, CancellationToken ct);
    Task<PagedResult<StockMovementResponse>> MovementsAsync(Guid productId, PageQuery query, CancellationToken ct);
}

public interface IOrderService
{
    Task<PagedResult<OrderResponse>> ListAsync(PageQuery query, Guid? customerId, OrderStatus? status, CancellationToken ct);
    Task<OrderResponse> GetAsync(Guid id, CancellationToken ct);
    Task<OrderResponse> CreateAsync(OrderWriteRequest request, CancellationToken ct);
    Task<OrderResponse> UpdateAsync(Guid id, OrderUpdateRequest request, CancellationToken ct);
    Task<OrderResponse> ConfirmAsync(Guid id, Guid version, CancellationToken ct);
    Task<OrderResponse> ShipAsync(Guid id, Guid version, CancellationToken ct);
    Task<OrderResponse> CancelAsync(Guid id, CancelOrderRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, Guid version, CancellationToken ct);
}

public interface IReportService
{
    Task<InventorySummaryResponse> InventoryAsync(CancellationToken ct);
    Task<PagedResult<LowStockResponse>> LowStockAsync(PageQuery query, CancellationToken ct);
    Task<SalesSummaryResponse> SalesAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct);
}
