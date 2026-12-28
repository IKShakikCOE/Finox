using System.ComponentModel.DataAnnotations;

namespace Calendar.Application.DTOs;

public sealed record CalendarEventDto(
    Guid Id,
    string Title,
    DateOnly Date,
    TimeOnly? Time,
    string Type,
    string? Description,
    string? Color,
    bool IsSystem,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed class SaveCalendarEventRequest
{
    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public DateOnly Date { get; set; }

    public TimeOnly? Time { get; set; }

    [Required, MaxLength(40)]
    public string Type { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [MaxLength(32)]
    public string? Color { get; set; }
}
