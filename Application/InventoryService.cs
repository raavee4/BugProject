using BugProject.Application.Contracts;
using BugProject.Domain;

namespace BugProject.Application;

public sealed class InventoryService(IProductRepository products, IUnitOfWork unitOfWork, TimeProvider timeProvider) : IInventoryService
{
    public Task<ProductResponse> AdjustAsync(Guid productId, StockAdjustmentRequest request, CancellationToken ct) =>
        unitOfWork.InTransactionAsync(async token =>
        {
            if (request.QuantityDelta is 0 or < -1000000 or > 1000000)
                throw new BusinessRuleException("Quantity delta must be nonzero and between -1000000 and 1000000.");
            var reason = Input.Required(request.Reason, "Reason", 500);
            var product = await products.GetAsync(productId, token) ?? throw new NotFoundException("Product", productId);
            Input.CheckVersion(product.Version, request.Version);
            var newQuantity = (long)product.QuantityOnHand + request.QuantityDelta;
            if (newQuantity < product.ReservedQuantity || newQuantity > int.MaxValue)
                throw new ConflictException("Adjustment would consume reserved stock or exceed the supported stock balance.");
            product.QuantityOnHand = (int)newQuantity;
            products.AddMovement(new StockMovement
            {
                ProductId = product.Id,
                Type = StockMovementType.Adjustment,
                OnHandDelta = request.QuantityDelta,
                ResultingOnHand = product.QuantityOnHand,
                ResultingReserved = product.ReservedQuantity,
                Reason = reason,
                OccurredAt = timeProvider.GetUtcNow()
            });
            await unitOfWork.SaveChangesAsync(token);
            return product.ToResponse();
        }, ct);

    public async Task<PagedResult<StockMovementResponse>> MovementsAsync(Guid productId, PageQuery query, CancellationToken ct)
    {
        query.Validate();
        _ = await products.GetAsync(productId, ct) ?? throw new NotFoundException("Product", productId);
        var (items, count) = await products.MovementsAsync(productId, query, ct);
        return new(items.Select(value => value.ToResponse()).ToList(), count, query.Page, query.PageSize);
    }
}
