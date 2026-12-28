using Calendar.Application.DTOs;
using Calendar.Application.Interfaces;
using Calendar.Domain;
using Calendar.Infrastructure.Persistence;
using Finox.Shared.Domain;
using Microsoft.EntityFrameworkCore;

namespace Calendar.Infrastructure.Services;

public sealed class CalendarEventService : ICalendarEventService
{
    private readonly CalendarDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IIdGenerator _idGen;

    public CalendarEventService(CalendarDbContext db, ICurrentUser user, IIdGenerator idGen)
    {
        _db = db;
        _user = user;
        _idGen = idGen;
    }

    public async Task<IReadOnlyList<CalendarEventDto>> ListAsync(DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        IQueryable<CalendarEvent> q = _db.CalendarEvents.AsNoTracking();
        if (from.HasValue) q = q.Where(e => e.Date >= from.Value);
        if (to.HasValue) q = q.Where(e => e.Date <= to.Value);

        return await q
            .OrderBy(e => e.Date)
            .ThenBy(e => e.Time)
            .Select(e => new CalendarEventDto(
                e.Id, e.Title, e.Date, e.Time, e.Type, e.Description, e.Color,
                e.OwnerId == null, e.CreatedAt, e.UpdatedAt))
            .ToListAsync(ct);
    }

    public async Task<CalendarEventDto> GetByIdAsync(Guid id, CancellationToken ct)
        => await _db.CalendarEvents.AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new CalendarEventDto(
                e.Id, e.Title, e.Date, e.Time, e.Type, e.Description, e.Color,
                e.OwnerId == null, e.CreatedAt, e.UpdatedAt))
            .FirstOrDefaultAsync(ct)
           ?? throw new NotFoundException($"No calendar event with id '{id}' was found.");

    public async Task<CalendarEventDto> CreateAsync(SaveCalendarEventRequest request, CancellationToken ct)
    {
        Validate(request);
        var entity = new CalendarEvent
        {
            Id = _idGen.NewId(),
            OwnerId = _user.Id,
            Title = request.Title.Trim(),
            Date = request.Date,
            Time = request.Time,
            Type = request.Type.Trim().ToUpperInvariant(),
            Description = request.Description?.Trim(),
            Color = request.Color?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.CalendarEvents.Add(entity);
        await _db.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task<CalendarEventDto> UpdateAsync(Guid id, SaveCalendarEventRequest request, CancellationToken ct)
    {
        Validate(request);
        var existing = await _db.CalendarEvents.FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException($"No calendar event with id '{id}' was found.");

        if (existing.OwnerId is null)
            throw new ValidationException("System calendar events cannot be modified.");

        existing.Title = request.Title.Trim();
        existing.Date = request.Date;
        existing.Time = request.Time;
        existing.Type = request.Type.Trim().ToUpperInvariant();
        existing.Description = request.Description?.Trim();
        existing.Color = request.Color?.Trim();
        existing.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Map(existing);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var existing = await _db.CalendarEvents.FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException($"No calendar event with id '{id}' was found.");

        if (existing.OwnerId is null)
            throw new ValidationException("System calendar events cannot be deleted.");

        _db.CalendarEvents.Remove(existing);
        await _db.SaveChangesAsync(ct);
    }

    private static void Validate(SaveCalendarEventRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
            throw ValidationException.ForField("title", "Title is required.");
        if (string.IsNullOrWhiteSpace(request.Type))
            throw ValidationException.ForField("type", "Type is required.");
    }

    private static CalendarEventDto Map(CalendarEvent e) => new(
        e.Id, e.Title, e.Date, e.Time, e.Type, e.Description, e.Color,
        e.OwnerId == null, e.CreatedAt, e.UpdatedAt);
}
