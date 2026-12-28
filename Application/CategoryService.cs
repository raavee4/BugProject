using BugProject.Application.Contracts;
using BugProject.Domain;

namespace BugProject.Application;

public sealed class CategoryService(ICategoryRepository categories, IUnitOfWork unitOfWork) : ICategoryService
{
    public async Task<PagedResult<CategoryResponse>> ListAsync(PageQuery query, CancellationToken ct)
    {
        query.Validate();
        var (items, count) = await categories.ListAsync(query, ct);
        return new(items.Select(value => value.ToResponse()).ToList(), count, query.Page, query.PageSize);
    }

    public async Task<CategoryResponse> GetAsync(Guid id, CancellationToken ct) => (await FindAsync(id, ct)).ToResponse();

    public async Task<CategoryResponse> CreateAsync(CategoryWriteRequest request, CancellationToken ct)
    {
        var category = new Category();
        await ApplyAsync(category, request, ct);
        categories.Add(category);
        await unitOfWork.SaveChangesAsync(ct);
        return category.ToResponse();
    }

    public async Task<CategoryResponse> UpdateAsync(Guid id, CategoryUpdateRequest request, CancellationToken ct)
    {
        var category = await FindAsync(id, ct);
        Input.CheckVersion(category.Version, request.Version);
        await ApplyAsync(category, request, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return category.ToResponse();
    }

    public async Task DeleteAsync(Guid id, Guid version, CancellationToken ct)
    {
        var category = await FindAsync(id, ct);
        Input.CheckVersion(category.Version, version);
        if (await categories.HasProductsAsync(id, ct)) throw new ConflictException("A category containing products cannot be deleted.");
        categories.Remove(category);
        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task ApplyAsync(Category category, CategoryWriteRequest request, CancellationToken ct)
    {
        var name = Input.Required(request.Name, "Name", 100);
        var normalized = name.ToUpperInvariant();
        if (await categories.NameExistsAsync(normalized, category.Id, ct)) throw new ConflictException("Category name already exists.");
        category.Name = name;
        category.NormalizedName = normalized;
        category.Description = null;
    }

    private async Task<Category> FindAsync(Guid id, CancellationToken ct) =>
        await categories.GetAsync(id, ct) ?? throw new NotFoundException("Category", id);
}
