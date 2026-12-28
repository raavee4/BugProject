using BugProject.Application.Contracts;
using BugProject.Domain;

namespace BugProject.Application;

public sealed class CustomerService(ICustomerRepository customers, IUnitOfWork unitOfWork) : ICustomerService
{
    public async Task<PagedResult<CustomerResponse>> ListAsync(PageQuery query, CancellationToken ct)
    {
        query.Validate();
        var (items, count) = await customers.ListAsync(query, ct);
        return new(items.Select(value => value.ToResponse()).ToList(), count, query.Page, query.PageSize);
    }

    public async Task<CustomerResponse> GetAsync(Guid id, CancellationToken ct) => (await FindAsync(id, ct)).ToResponse();

    public async Task<CustomerResponse> CreateAsync(CustomerWriteRequest request, CancellationToken ct)
    {
        var customer = new Customer();
        await ApplyAsync(customer, request, ct);
        customers.Add(customer);
        await unitOfWork.SaveChangesAsync(ct);
        return customer.ToResponse();
    }

    public async Task<CustomerResponse> UpdateAsync(Guid id, CustomerUpdateRequest request, CancellationToken ct)
    {
        var customer = await FindAsync(id, ct);
        await ApplyAsync(customer, request, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return customer.ToResponse();
    }

    public async Task DeleteAsync(Guid id, Guid version, CancellationToken ct)
    {
        var customer = await FindAsync(id, ct);
        Input.CheckVersion(customer.Version, version);
        if (await customers.HasOrdersAsync(id, ct)) throw new ConflictException("A customer with orders cannot be deleted. Deactivate it instead.");
        customers.Remove(customer);
        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task ApplyAsync(Customer customer, CustomerWriteRequest request, CancellationToken ct)
    {
        var email = Input.Required(request.Email, "Email", 254);
        if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
            throw new BusinessRuleException("Email must be a valid email address.");
        var normalized = email.ToUpperInvariant();
        if (await customers.EmailExistsAsync(normalized, customer.Id, ct)) throw new ConflictException("Customer email already exists.");
        customer.Name = Input.Required(request.Name, "Name", 150);
        customer.Email = email;
        customer.NormalizedEmail = normalized;
        customer.Phone = null;
        customer.ShippingAddress = Input.Required(request.ShippingAddress, "Shipping address", 500);
        customer.IsActive = request.IsActive;
    }

    private async Task<Customer> FindAsync(Guid id, CancellationToken ct) =>
        await customers.GetAsync(id, ct) ?? throw new NotFoundException("Customer", id);
}
