using BugProject.Application;
using BugProject.Application.Contracts;
using BugProject.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace BugProject.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController(IOrderService service) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<OrderResponse>> List([FromQuery] PageQuery query, [FromQuery] Guid? customerId,
        [FromQuery] OrderStatus? status, CancellationToken ct) => service.ListAsync(query, customerId, status, ct);

    [HttpGet("{id:guid}")]
    public Task<OrderResponse> Get(Guid id, CancellationToken ct) => service.GetAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<OrderResponse>> Create(OrderWriteRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    [HttpPut("{id:guid}")]
    public Task<OrderResponse> Update(Guid id, OrderUpdateRequest request, CancellationToken ct) => service.UpdateAsync(id, request, ct);

    [HttpPost("{id:guid}/confirm")]
    public Task<OrderResponse> Confirm(Guid id, VersionRequest request, CancellationToken ct) => service.ConfirmAsync(id, request.Version, ct);

    [HttpPost("{id:guid}/ship")]
    public Task<OrderResponse> Ship(Guid id, VersionRequest request, CancellationToken ct) => service.ShipAsync(id, request.Version, ct);

    [HttpPost("{id:guid}/cancel")]
    public Task<OrderResponse> Cancel(Guid id, CancelOrderRequest request, CancellationToken ct) => service.CancelAsync(id, request, ct);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, [FromQuery, BindRequired] Guid version, CancellationToken ct)
    {
        await service.DeleteAsync(id, version, ct);
        return NoContent();
    }
}
