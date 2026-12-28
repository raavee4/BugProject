using BugProject.Application;
using BugProject.Application.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace BugProject.Controllers;

[ApiController]
[Route("api/reports")]
public sealed class ReportsController(IReportService service) : ControllerBase
{
    [HttpGet("inventory")]
    public Task<InventorySummaryResponse> Inventory(CancellationToken ct) => service.InventoryAsync(ct);

    [HttpGet("low-stock")]
    public Task<PagedResult<LowStockResponse>> LowStock([FromQuery] PageQuery query, CancellationToken ct) => service.LowStockAsync(query, ct);

    [HttpGet("sales")]
    public Task<SalesSummaryResponse> Sales([FromQuery, BindRequired] DateTimeOffset from,
        [FromQuery, BindRequired] DateTimeOffset to, CancellationToken ct) => service.SalesAsync(from, to, ct);
}
