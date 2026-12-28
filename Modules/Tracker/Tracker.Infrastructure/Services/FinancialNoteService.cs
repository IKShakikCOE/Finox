using Finox.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using Tracker.Application.DTOs.Notes;
using Tracker.Application.Interfaces;
using Tracker.Domain;
using Tracker.Infrastructure.Persistence;

namespace Tracker.Infrastructure.Services;

public sealed class FinancialNoteService : IFinancialNoteService
{
    private readonly TrackerDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IIdGenerator _idGenerator;

    public FinancialNoteService(TrackerDbContext db, ICurrentUser currentUser, IIdGenerator idGenerator)
    {
        _db = db;
        _currentUser = currentUser;
        _idGenerator = idGenerator;
    }

    public async Task<IReadOnlyList<FinancialNoteDto>> GetAllAsync(NoteCategory? category, bool remindersOnly, CancellationToken ct)
    {
        IQueryable<FinancialNote> query = _db.FinancialNotes.AsNoTracking();

        if (category.HasValue)
            query = query.Where(n => n.Category == category.Value);

        if (remindersOnly)
            query = query.Where(n => n.IsReminderSet);

        return await query
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new FinancialNoteDto(
                n.Id,
                n.Title,
                n.Content,
                n.Category,
                n.Priority,
                n.DueDate,
                n.IsReminderSet,
                n.CreatedDate))
            .ToListAsync(ct);
    }

    public async Task<FinancialNoteDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return await _db.FinancialNotes
            .AsNoTracking()
            .Where(n => n.Id == id)
            .Select(n => new FinancialNoteDto(
                n.Id,
                n.Title,
                n.Content,
                n.Category,
                n.Priority,
                n.DueDate,
                n.IsReminderSet,
                n.CreatedDate))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<FinancialNoteDto> CreateAsync(CreateFinancialNoteRequest request, CancellationToken ct)
    {
        var title = request.Title.Trim();
        var content = request.Content.Trim();

        if (string.IsNullOrWhiteSpace(title))
            throw ValidationException.ForField("title", "Title is required.");

        if (string.IsNullOrWhiteSpace(content))
            throw ValidationException.ForField("content", "Content is required.");

        var now = DateTime.UtcNow;
        var note = new FinancialNote
        {
            Id = _idGenerator.NewId(),
            OwnerId = _currentUser.Id,
            Title = title,
            Content = content,
            Category = request.Category,
            Priority = request.Priority,
            DueDate = request.DueDate,
            IsReminderSet = request.IsReminderSet ?? request.DueDate.HasValue,
            CreatedDate = DateOnly.FromDateTime(now),
            CreatedAt = now
        };

        _db.FinancialNotes.Add(note);
        await _db.SaveChangesAsync(ct);
        return MapToDto(note);
    }

    public async Task<FinancialNoteDto> UpdateAsync(Guid id, UpdateFinancialNoteRequest request, CancellationToken ct)
    {
        var existing = await _db.FinancialNotes.FirstOrDefaultAsync(n => n.Id == id, ct)
            ?? throw new NotFoundException($"No FinancialNote with id '{id}' was found.");

        var title = request.Title.Trim();
        var content = request.Content.Trim();

        if (string.IsNullOrWhiteSpace(title))
            throw ValidationException.ForField("title", "Title is required.");

        if (string.IsNullOrWhiteSpace(content))
            throw ValidationException.ForField("content", "Content is required.");

        existing.Title = title;
        existing.Content = content;
        existing.Category = request.Category;
        existing.Priority = request.Priority;
        existing.DueDate = request.DueDate;
        existing.IsReminderSet = request.IsReminderSet ?? request.DueDate.HasValue;
        existing.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return MapToDto(existing);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var existing = await _db.FinancialNotes.FirstOrDefaultAsync(n => n.Id == id, ct)
            ?? throw new NotFoundException($"No FinancialNote with id '{id}' was found.");

        _db.FinancialNotes.Remove(existing);
        await _db.SaveChangesAsync(ct);
    }

    private static FinancialNoteDto MapToDto(FinancialNote n) => new(
        n.Id,
        n.Title,
        n.Content,
        n.Category,
        n.Priority,
        n.DueDate,
        n.IsReminderSet,
        n.CreatedDate);
}
