using System.ComponentModel.DataAnnotations;

namespace BugProject.Application;

public sealed class PageQuery
{
    [Range(1, int.MaxValue)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 20;
    [StringLength(100)] public string? Search { get; set; }
    internal int Offset => checked((Page - 1) * PageSize);

    public void Validate()
    {
        if (Page < 1 || PageSize is < 1 or > 100 || (long)(Page - 1) * PageSize > int.MaxValue)
            throw new BusinessRuleException("Pagination is outside the supported range.");
        if (Search?.Length > 100)
            throw new BusinessRuleException("Search cannot exceed 100 characters.");
    }
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => TotalCount / PageSize;
}

public sealed class BusinessRuleException(string message) : Exception(message);
public sealed class NotFoundException(string resource, Guid id) : Exception($"{resource} '{id}' was not found.");
public sealed class ConflictException(string message) : Exception(message);

public static class Input
{
    public static string Required(string value, string field, int maximum)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > maximum)
            throw new BusinessRuleException($"{field} must contain 1 to {maximum} non-whitespace characters.");
        return value.Trim();
    }

    public static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static void CheckVersion(Guid actual, Guid expected)
    {
        if (expected == Guid.Empty || actual != expected)
            throw new ConflictException("The resource changed. Reload it and retry with its current version.");
    }

    public static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
