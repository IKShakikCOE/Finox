using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Tracker.Application.DTOs.Notes;
using Tracker.Application.Interfaces;
using Tracker.Domain;

namespace Tracker.API.Controllers;

[ApiController]
[Route("api/financial-notes")]
public sealed class FinancialNotesController : ControllerBase
{
    private readonly IFinancialNoteService _noteService;

    public FinancialNotesController(IFinancialNoteService noteService)
        => _noteService = noteService;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<FinancialNoteDto>>> GetAll(
        [FromQuery] NoteCategory? category,
        [FromQuery] bool remindersOnly = false,
        CancellationToken ct = default)
        => Ok(await _noteService.GetAllAsync(category, remindersOnly, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<FinancialNoteDto>> GetById(Guid id, CancellationToken ct)
    {
        var note = await _noteService.GetByIdAsync(id, ct);
        return note is null ? NotFound() : Ok(note);
    }

    [HttpPost]
    public async Task<ActionResult<FinancialNoteDto>> Create([FromBody] CreateFinancialNoteRequest request, CancellationToken ct)
    {
        var created = await _noteService.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<FinancialNoteDto>> Update(Guid id, [FromBody] UpdateFinancialNoteRequest request, CancellationToken ct)
        => Ok(await _noteService.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _noteService.DeleteAsync(id, ct);
        return NoContent();
    }
}
