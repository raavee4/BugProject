using BugProject.Application.Contracts;

namespace BugProject.Application;

public sealed class ReportService(IReportRepository reports) : IReportService
{
    public Task<InventorySummaryResponse> InventoryAsync(CancellationToken ct) => reports.InventorySummaryAsync(ct);

    public async Task<PagedResult<LowStockResponse>> LowStockAsync(PageQuery query, CancellationToken ct)
    {
        query.Validate();
        var (items, count) = await reports.LowStockAsync(query, ct);
        return new(items, count, query.Page, query.PageSize);
    }

    public Task<SalesSummaryResponse> SalesAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        if (from >= to || to - from > TimeSpan.FromDays(366))
            throw new BusinessRuleException("Sales interval must be increasing and at most 366 days; 'to' is exclusive.");
        return reports.SalesAsync(from.ToUniversalTime(), to.ToUniversalTime(), ct);
    }
}