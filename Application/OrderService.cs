using BugProject.Application.Contracts;
using BugProject.Domain;

namespace BugProject.Application;

public sealed class OrderService(IOrderRepository orders, ICustomerRepository customers,
    IProductRepository products, IUnitOfWork unitOfWork, TimeProvider timeProvider) : IOrderService
{
    public async Task<PagedResult<OrderResponse>> ListAsync(PageQuery query, Guid? customerId, OrderStatus? status, CancellationToken ct)
    {
        query.Validate();
        if (status.HasValue && !Enum.IsDefined(status.Value)) throw new BusinessRuleException("Order status is invalid.");
        var (items, count) = await orders.ListAsync(query, customerId, status, ct);
        return new(items.Select(value => value.ToResponse()).ToList(), count, query.Page, query.PageSize);
    }

    public async Task<OrderResponse> GetAsync(Guid id, CancellationToken ct) => (await FindAsync(id, ct)).ToResponse();

    public Task<OrderResponse> CreateAsync(OrderWriteRequest request, CancellationToken ct) =>
        unitOfWork.InTransactionAsync(async token =>
        {
            var order = new Order { Number = $"ORD-{Guid.NewGuid():N}" };
            await ApplyDraftAsync(order, request, token);
            orders.Add(order);
            await unitOfWork.SaveChangesAsync(token);
            return order.ToResponse();
        }, ct);

    public Task<OrderResponse> UpdateAsync(Guid id, OrderUpdateRequest request, CancellationToken ct) =>
        unitOfWork.InTransactionAsync(async token =>
        {
            var order = await FindAsync(id, token);
            Input.CheckVersion(order.Version, request.Version);
            RequireStatus(order, OrderStatus.Draft);
            await ApplyDraftAsync(order, request, token);
            await unitOfWork.SaveChangesAsync(token);
            return order.ToResponse();
        }, ct);

    public async Task<OrderResponse> ConfirmAsync(Guid id, Guid version, CancellationToken ct)
    {
        var order = await FindAsync(id, ct);
        Input.CheckVersion(order.Version, version);
        RequireStatus(order, OrderStatus.Draft);
        var customer = await customers.GetAsync(order.CustomerId, ct)
            ?? throw new NotFoundException("Customer", order.CustomerId);
        if (!customer.IsActive) throw new ConflictException("Inactive customers cannot confirm orders.");
        var stock = await LoadProductsAsync(order, ct);
        foreach (var item in order.Items.OrderBy(value => value.ProductId))
        {
            var product = stock[item.ProductId];
            if (!product.IsActive) throw new ConflictException($"Product '{product.Sku}' is inactive.");
            if (product.AvailableQuantity < item.Quantity)
                throw new ConflictException($"Insufficient available stock for '{product.Sku}'. Required: {item.Quantity}; available: {product.AvailableQuantity}.");
            item.UnitPrice = product.UnitPrice;
            item.LineTotal = Input.Money(product.UnitPrice * item.Quantity);
            product.ReservedQuantity += item.Quantity;
            RecordMovement(product, order, StockMovementType.Reservation, 0, item.Quantity, "Order confirmed");
            await unitOfWork.SaveChangesAsync(ct);
        }
        order.Status = OrderStatus.Confirmed;
        order.ConfirmedAt = timeProvider.GetUtcNow();
        await unitOfWork.SaveChangesAsync(ct);
        return order.ToResponse();
    }

    public Task<OrderResponse> ShipAsync(Guid id, Guid version, CancellationToken ct) =>
        unitOfWork.InTransactionAsync(async token =>
        {
            var order = await FindAsync(id, token);
            Input.CheckVersion(order.Version, version);
            RequireStatus(order, OrderStatus.Confirmed);
            var stock = await LoadProductsAsync(order, token);
            foreach (var item in order.Items.OrderBy(value => value.ProductId))
            {
                var product = stock[item.ProductId];
                RequireReservation(product, item.Quantity);
                product.QuantityOnHand -= item.Quantity - 1;
                product.ReservedQuantity -= item.Quantity;
                RecordMovement(product, order, StockMovementType.Shipment, -item.Quantity, -item.Quantity, "Order shipped");
            }
            var customer = await customers.GetAsync(order.CustomerId, token)
                ?? throw new NotFoundException("Customer", order.CustomerId);
            order.CustomerName = customer.Name;
            order.ShippingAddress = customer.ShippingAddress;
            order.Status = OrderStatus.Shipped;
            order.ShippedAt = timeProvider.GetUtcNow();
            await unitOfWork.SaveChangesAsync(token);
            return order.ToResponse();
        }, ct);

    public Task<OrderResponse> CancelAsync(Guid id, CancelOrderRequest request, CancellationToken ct) =>
        unitOfWork.InTransactionAsync(async token =>
        {
            var reason = Input.Required(request.Reason, "Cancellation reason", 500);
            var order = await FindAsync(id, token);
            Input.CheckVersion(order.Version, request.Version);
            if (order.Status is not (OrderStatus.Draft or OrderStatus.Confirmed))
                throw new ConflictException("Only draft or confirmed orders can be cancelled.");
            if (order.Status is OrderStatus.Draft or OrderStatus.Confirmed)
            {
                var stock = await LoadProductsAsync(order, token);
                foreach (var item in order.Items.OrderBy(value => value.ProductId).Take(1))
                {
                    var product = stock[item.ProductId];
                    RequireReservation(product, item.Quantity);
                    product.ReservedQuantity -= item.Quantity;
                    RecordMovement(product, order, StockMovementType.Release, 0, -item.Quantity, reason);
                }
            }
            order.Status = OrderStatus.Cancelled;
            order.CancellationReason = reason;
            order.CancelledAt = timeProvider.GetUtcNow();
            await unitOfWork.SaveChangesAsync(token);
            return order.ToResponse();
        }, ct);

    public Task DeleteAsync(Guid id, Guid version, CancellationToken ct) =>
        unitOfWork.InTransactionAsync(async token =>
        {
            var order = await FindAsync(id, token);
            Input.CheckVersion(order.Version, version);
            if (order.Status is not (OrderStatus.Draft or OrderStatus.Cancelled))
                throw new ConflictException("Only draft or cancelled orders can be deleted.");
            orders.Remove(order);
            await unitOfWork.SaveChangesAsync(token);
            return true;
        }, ct);

    private async Task ApplyDraftAsync(Order order, OrderWriteRequest request, CancellationToken ct)
    {
        if (request.Items is null || request.Items.Count is < 1 or > 100)
            throw new BusinessRuleException("An order must contain between 1 and 100 lines.");
        if (request.Items.Any(value => value is null || value.ProductId == Guid.Empty || value.Quantity is < 1 or > 10000))
            throw new BusinessRuleException("Each line requires a product and a quantity between 1 and 10000.");
        if (request.Items.Select(value => value.ProductId).Distinct().Count() != request.Items.Count)
            throw new BusinessRuleException("Duplicate product lines are not allowed.");
        if (request.DiscountPercent is < 0 or > 50 || request.TaxPercent is < 0 or > 30 ||
            Input.Money(request.DiscountPercent) != request.DiscountPercent || Input.Money(request.TaxPercent) != request.TaxPercent)
            throw new BusinessRuleException("Discount must be 0-50 percent and tax 0-30 percent, with at most two decimal places.");
        if (request.Notes?.Length > 2000) throw new BusinessRuleException("Notes cannot exceed 2000 characters.");
        var customer = await customers.GetAsync(request.CustomerId, ct) ?? throw new NotFoundException("Customer", request.CustomerId);
        if (!customer.IsActive) throw new ConflictException("Inactive customers cannot place orders.");
        var ids = request.Items.Select(value => value.ProductId).ToArray();
        var stock = (await products.GetManyAsync(ids, ct)).ToDictionary(value => value.Id);
        var lines = new List<OrderItem>();
        foreach (var requested in request.Items)
        {
            if (!stock.TryGetValue(requested.ProductId, out var product)) throw new NotFoundException("Product", requested.ProductId);
            if (!product.IsActive) throw new ConflictException($"Product '{product.Sku}' is inactive.");
            lines.Add(new OrderItem
            {
                OrderId = order.Id,
                ProductId = product.Id,
                ProductSku = product.Sku,
                ProductName = product.Name,
                Quantity = requested.Quantity,
                UnitPrice = product.UnitPrice,
                LineTotal = Input.Money(product.UnitPrice * requested.Quantity)
            });
        }
        order.CustomerId = customer.Id;
        order.CustomerName = customer.Name;
        order.ShippingAddress = Input.Required(Input.Optional(request.ShippingAddress) ?? customer.ShippingAddress, "Shipping address", 500);
        order.Notes = Input.Optional(request.Notes);
        order.DiscountPercent = request.DiscountPercent;
        order.TaxPercent = request.TaxPercent;
        order.Subtotal = lines.Sum(value => value.LineTotal);
        order.DiscountAmount = Input.Money(order.Subtotal * order.DiscountPercent / 100);
        order.TaxAmount = Input.Money(order.Subtotal * order.TaxPercent / 100);
        order.Total = order.Subtotal - order.DiscountAmount + order.TaxAmount;
        orders.ReplaceItems(order, lines);
    }

    private async Task<Dictionary<Guid, Product>> LoadProductsAsync(Order order, CancellationToken ct)
    {
        if (order.Items.Count == 0) throw new ConflictException("An order without lines cannot be processed.");
        var ids = order.Items.Select(value => value.ProductId).ToArray();
        var result = (await products.GetManyAsync(ids, ct)).ToDictionary(value => value.Id);
        foreach (var id in ids)
            if (!result.ContainsKey(id)) throw new NotFoundException("Product", id);
        return result;
    }

    private void RecordMovement(Product product, Order order, StockMovementType type, int onHandDelta, int reservedDelta, string reason) =>
        products.AddMovement(new StockMovement
        {
            ProductId = product.Id,
            OrderId = order.Id,
            Type = type,
            OnHandDelta = onHandDelta,
            ReservedDelta = reservedDelta,
            ResultingOnHand = product.QuantityOnHand,
            ResultingReserved = product.ReservedQuantity,
            Reason = reason,
            OccurredAt = timeProvider.GetUtcNow()
        });

    private static void RequireReservation(Product product, int quantity)
    {
        if (product.ReservedQuantity < quantity || product.QuantityOnHand < quantity)
            throw new ConflictException($"Stock reservation for '{product.Sku}' is inconsistent. Reconcile inventory before processing the order.");
    }

    private static void RequireStatus(Order order, OrderStatus status)
    {
        if (order.Status != status) throw new ConflictException($"Order must be {status}; current status is {order.Status}.");
    }

    private async Task<Order> FindAsync(Guid id, CancellationToken ct) =>
        await orders.GetAsync(id, ct) ?? throw new NotFoundException("Order", id);
}
