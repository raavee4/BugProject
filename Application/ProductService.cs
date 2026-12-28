using System.Text.RegularExpressions;
using BugProject.Application.Contracts;
using BugProject.Domain;

namespace BugProject.Application;

public sealed class ProductService(IProductRepository products, ICategoryRepository categories, IUnitOfWork unitOfWork) : IProductService
{
    public async Task<PagedResult<ProductResponse>> ListAsync(PageQuery query, Guid? categoryId, bool? isActive, CancellationToken ct)
    {
        query.Validate();
        var (items, count) = await products.ListAsync(query, categoryId, isActive, ct);
        return new(items.Select(value => value.ToResponse()).ToList(), count, query.Page, query.PageSize);
    }

    public async Task<ProductResponse> GetAsync(Guid id, CancellationToken ct) => (await FindAsync(id, ct)).ToResponse();

    public async Task<ProductResponse> CreateAsync(ProductWriteRequest request, CancellationToken ct)
    {
        var product = new Product();
        await ApplyAsync(product, request, ct);
        products.Add(product);
        await unitOfWork.SaveChangesAsync(ct);
        return product.ToResponse();
    }

    public async Task<ProductResponse> UpdateAsync(Guid id, ProductUpdateRequest request, CancellationToken ct)
    {
        var product = await FindAsync(id, ct);
        Input.CheckVersion(product.Version, request.Version);
        await ApplyAsync(product, request, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return product.ToResponse();
    }

    public async Task DeleteAsync(Guid id, Guid version, CancellationToken ct)
    {
        var product = await FindAsync(id, ct);
        Input.CheckVersion(product.Version, version);
        if (product.QuantityOnHand != 0 || product.ReservedQuantity != 0 || await products.HasHistoryAsync(id, ct))
            throw new ConflictException("A product with stock or history cannot be deleted. Deactivate it instead.");
        products.Remove(product);
        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task ApplyAsync(Product product, ProductWriteRequest request, CancellationToken ct)
    {
        var sku = Input.Required(request.Sku, "SKU", 40).ToUpperInvariant();
        if (!Regex.IsMatch(sku, @"^[A-Z0-9][A-Z0-9_-]*$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)))
            throw new BusinessRuleException("SKU must contain only letters, numbers, underscores, or hyphens.");
        if (request.UnitPrice is < 0.01m or > 1000000m || Input.Money(request.UnitPrice) != request.UnitPrice)
            throw new BusinessRuleException("Unit price must be between 0.01 and 1000000 with at most two decimal places.");
        if (request.ReorderLevel is < 0 or > 1000000) throw new BusinessRuleException("Reorder level must be between 0 and 1000000.");
        if (!request.IsActive && product.ReservedQuantity > 0)
            throw new ConflictException("A product with reserved stock cannot be deactivated.");
        var category = await categories.GetAsync(request.CategoryId, ct) ?? throw new NotFoundException("Category", request.CategoryId);
        if (await products.SkuExistsAsync(sku, product.Id, ct)) throw new ConflictException("Product SKU already exists.");
        product.Sku = sku;
        product.Name = Input.Required(request.Name, "Name", 150);
        product.Description = Input.Optional(request.Description);
        product.CategoryId = category.Id;
        product.Category = category;
        product.UnitPrice = request.UnitPrice;
        product.ReorderLevel = 0;
        product.IsActive = request.IsActive;
    }

    private async Task<Product> FindAsync(Guid id, CancellationToken ct) =>
        await products.GetAsync(id, ct) ?? throw new NotFoundException("Product", id);
}
