using Calendar.Domain;
using Calendar.Infrastructure.Persistence;
using Finox.Shared.Application;
using Finox.Shared.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Calendar.API.Controllers;

/// <summary>Calendar events: GET (with from/to date-range filters), POST, PUT, DELETE.</summary>
[ApiController]
[Route("api/calendar/events")]
public sealed class CalendarController : ControllerBase
{
    private readonly CalendarDbContext _db;
    private readonly ICrudService<CalendarEvent> _crud;

    public CalendarController(CalendarDbContext db, ICrudService<CalendarEvent> crud)
    {
        _db = db;
        _crud = crud;
    }

    [HttpGet]
    public async Task<ActionResult<List<CalendarEvent>>> List(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        IQueryable<CalendarEvent> q = _db.CalendarEvents.AsNoTracking();
        if (from.HasValue) q = q.Where(e => e.Date >= from.Value);
        if (to.HasValue) q = q.Where(e => e.Date <= to.Value);

        return Ok(await q.OrderBy(e => e.Date).ThenBy(e => e.Time).ToListAsync(ct));
    }

    [HttpPost]
    public async Task<ActionResult<CalendarEvent>> Create([FromBody] CalendarEvent input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.Title) || string.IsNullOrWhiteSpace(input.Type))
            throw new ValidationException("title and type are required.");
        return StatusCode(StatusCodes.Status201Created, await _crud.CreateAsync(input, ct));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CalendarEvent>> Update(Guid id, [FromBody] CalendarEvent input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.Title) || string.IsNullOrWhiteSpace(input.Type))
            throw new ValidationException("title and type are required.");
        return Ok(await _crud.UpdateAsync(id, input, ct));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _crud.DeleteAsync(id, ct);
        return NoContent();
    }
}
