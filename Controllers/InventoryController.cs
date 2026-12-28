using BugProject.Application;
using BugProject.Application.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace BugProject.Controllers;

[ApiController]
[Route("api/inventory")]
public sealed class InventoryController(IInventoryService service) : ControllerBase
{
    [HttpPost("{productId:guid}/adjustments")]
    public Task<ProductResponse> Adjust(Guid productId, StockAdjustmentRequest request, CancellationToken ct) =>
        service.AdjustAsync(productId, request, ct);

    [HttpGet("{productId:guid}/movements")]
    public Task<PagedResult<StockMovementResponse>> Movements(Guid productId, [FromQuery] PageQuery query, CancellationToken ct) =>
        service.MovementsAsync(productId, query, ct);
}
