using Calendar.Application.DTOs;
using Calendar.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Calendar.API.Controllers;

[ApiController]
[Route("api/calendar/events")]
public sealed class CalendarController : ControllerBase
{
    private readonly ICalendarEventService _service;

    public CalendarController(ICalendarEventService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CalendarEventDto>>> List(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
        => Ok(await _service.ListAsync(from, to, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CalendarEventDto>> GetById(Guid id, CancellationToken ct)
        => Ok(await _service.GetByIdAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<CalendarEventDto>> Create([FromBody] SaveCalendarEventRequest request, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await _service.CreateAsync(request, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CalendarEventDto>> Update(Guid id, [FromBody] SaveCalendarEventRequest request, CancellationToken ct)
        => Ok(await _service.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }
}
