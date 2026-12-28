using System.ComponentModel.DataAnnotations;

namespace BugProject.Application.Contracts;

public class CustomerWriteRequest
{
    [Required, StringLength(150)] public string Name { get; set; } = string.Empty;
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = string.Empty;
    [StringLength(30)] public string? Phone { get; set; }
    [Required, StringLength(500)] public string ShippingAddress { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public sealed class CustomerUpdateRequest : CustomerWriteRequest
{
    public Guid Version { get; set; }
}

public sealed record CustomerResponse(Guid Id, string Name, string Email, string? Phone,
    string ShippingAddress, bool IsActive, Guid Version, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
