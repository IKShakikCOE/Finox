using Finox.Shared.Domain;

namespace Calendar.Domain;

public sealed class CalendarEvent : IOwnedEntity
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; } // null = shared system calendar event

    public string Title { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public TimeOnly? Time { get; set; }
    public string Type { get; set; } = string.Empty;   // PAYMENT | MEETING | REMINDER | DEADLINE
    public string? Description { get; set; }
    public string? Color { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
