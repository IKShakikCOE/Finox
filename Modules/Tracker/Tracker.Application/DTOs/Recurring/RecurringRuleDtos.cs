using System.ComponentModel.DataAnnotations;
using Tracker.Domain;

namespace Tracker.Application.DTOs.Recurring;

public sealed record RecurringRuleDto(
    Guid Id,
    string Title,
    FlowType Type,
    RecurringFrequency Frequency,
    decimal Amount,
    Guid? AccountId,
    Guid? CategoryId,
    DateOnly NextExecutionDate,
    bool AutoPost,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed class SaveRecurringRuleRequest
{
    [Required, MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public FlowType Type { get; set; }

    [Required]
    public RecurringFrequency Frequency { get; set; }

    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }

    public Guid? AccountId { get; set; }
    public Guid? CategoryId { get; set; }

    [Required]
    public DateOnly NextExecutionDate { get; set; }

    public bool AutoPost { get; set; }
    public bool IsActive { get; set; } = true;
}
