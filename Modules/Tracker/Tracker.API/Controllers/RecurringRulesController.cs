using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Tracker.Application;
using Tracker.Application.DTOs.Recurring;

namespace Tracker.API.Controllers;

[ApiController]
[Route("api/recurring")]
public sealed class RecurringRulesController : ControllerBase
{
    private readonly IRecurringRuleService _service;

    public RecurringRulesController(IRecurringRuleService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RecurringRuleDto>>> List(CancellationToken ct)
        => Ok(await _service.ListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RecurringRuleDto>> GetById(Guid id, CancellationToken ct)
        => Ok(await _service.GetByIdAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<RecurringRuleDto>> Create([FromBody] SaveRecurringRuleRequest request, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _service.CreateAsync(request, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<RecurringRuleDto>> Update(Guid id, [FromBody] SaveRecurringRuleRequest request, CancellationToken ct)
        => Ok(await _service.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }
}
