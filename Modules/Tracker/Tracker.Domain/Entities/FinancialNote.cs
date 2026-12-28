using Finox.Shared.Domain;

namespace Tracker.Domain;

/// <summary>Personal financial note mapped to <c>tracker.financial_notes</c>.</summary>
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

    public DateTime? DeletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
