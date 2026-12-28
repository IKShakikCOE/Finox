using System.ComponentModel.DataAnnotations;
using Tracker.Domain;

namespace Tracker.Application.DTOs.Goals;

public sealed record GoalContributionDto(
    Guid Id,
    Guid GoalId,
    GoalContributionType Type,
    decimal Amount,
    Guid? AccountId,
    Guid? TransactionId,
    DateOnly Date,
    string Note,
    decimal BalanceAfter,
    DateTime CreatedAt);

public sealed record GoalDto(
    Guid Id,
    string Name,
    Guid? CategoryId,
    decimal TargetAmount,
    decimal CurrentSavedAmount,
    DateOnly StartDate,
    DateOnly TargetDate,
    int MonthsRemaining,
    decimal RequiredMonthlyDeposit,
    decimal PercentCompleted,
    GoalStatus Status,
    string IconClass,
    string ColorHex,
    IReadOnlyList<GoalContributionDto> History,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed class SaveGoalRequest
{
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    public Guid? CategoryId { get; set; }

    [Range(0.01, double.MaxValue)]
    public decimal TargetAmount { get; set; }

    [Range(0, double.MaxValue)]
    public decimal CurrentSavedAmount { get; set; }

    [Required]
    public DateOnly StartDate { get; set; }

    [Required]
    public DateOnly TargetDate { get; set; }

    public GoalStatus Status { get; set; } = GoalStatus.IN_PROGRESS;

    [MaxLength(80)]
    public string IconClass { get; set; } = string.Empty;

    [MaxLength(32)]
    public string ColorHex { get; set; } = string.Empty;
}

public sealed class RecordGoalContributionRequest
{
    [Required]
    public GoalContributionType Type { get; set; }

    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }

    public Guid? AccountId { get; set; }
    public Guid? TransactionId { get; set; }
    public DateOnly? Date { get; set; }

    [MaxLength(500)]
    public string Note { get; set; } = string.Empty;
}
