using Finox.Shared.Domain;

namespace Tracker.Domain;

/// <summary>
/// Personal financial note (tax slip, loan memo, agreement, or general reminder).
/// </summary>
public sealed class FinancialNote : IOwnedEntity
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public NoteCategory Category { get; set; } = NoteCategory.GENERAL;
    public NotePriority Priority { get; set; } = NotePriority.MEDIUM;

    public DateOnly? DueDate { get; set; }
    public bool IsReminderSet { get; set; }

    public DateOnly CreatedDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
