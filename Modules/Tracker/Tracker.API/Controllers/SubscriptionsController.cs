using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Tracker.Application;
using Tracker.Application.DTOs.Subscriptions;

namespace Tracker.API.Controllers;

[ApiController]
[Route("api/subscriptions")]
public sealed class SubscriptionsController : ControllerBase
{
    private readonly ISubscriptionService _service;

    public SubscriptionsController(ISubscriptionService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SubscriptionDto>>> List(CancellationToken ct)
        => Ok(await _service.ListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SubscriptionDto>> GetById(Guid id, CancellationToken ct)
        => Ok(await _service.GetByIdAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<SubscriptionDto>> Create([FromBody] SaveSubscriptionRequest request, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _service.CreateAsync(request, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<SubscriptionDto>> Update(Guid id, [FromBody] SaveSubscriptionRequest request, CancellationToken ct)
        => Ok(await _service.UpdateAsync(id, request, ct));

    [HttpPost("{id:guid}/payments")]
    public async Task<ActionResult<SubscriptionDto>> RecordPayment(Guid id, [FromBody] RecordSubscriptionPaymentRequest request, CancellationToken ct)
        => Ok(await _service.RecordPaymentAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }
}
