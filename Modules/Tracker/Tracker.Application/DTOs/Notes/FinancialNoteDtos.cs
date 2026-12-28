using System.ComponentModel.DataAnnotations;
using Tracker.Domain;

namespace Tracker.Application.DTOs.Notes;

public sealed record FinancialNoteDto(
    Guid Id,
    string Title,
    string Content,
    NoteCategory Category,
    NotePriority Priority,
    DateOnly? DueDate,
    bool IsReminderSet,
    DateOnly CreatedDate
);

public sealed class CreateFinancialNoteRequest
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(5000)]
    public string Content { get; set; } = string.Empty;

    public NoteCategory Category { get; set; } = NoteCategory.GENERAL;

    public NotePriority Priority { get; set; } = NotePriority.MEDIUM;

    public DateOnly? DueDate { get; set; }

    public bool? IsReminderSet { get; set; }
}

public sealed class UpdateFinancialNoteRequest
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(5000)]
    public string Content { get; set; } = string.Empty;

    public NoteCategory Category { get; set; } = NoteCategory.GENERAL;

    public NotePriority Priority { get; set; } = NotePriority.MEDIUM;

    public DateOnly? DueDate { get; set; }

    public bool? IsReminderSet { get; set; }
}
