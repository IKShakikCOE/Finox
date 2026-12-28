using System.ComponentModel.DataAnnotations;
using Tracker.Domain;

namespace Tracker.Application.DTOs.Budgets;

public sealed record BudgetCategoryRefDto(Guid Id, string Name, string? Icon, string? Color, Guid? ParentId);

public sealed record BudgetDto(
    Guid Id,
    Guid CategoryId,
    BudgetCategoryRefDto? Category,
    decimal AllocatedAmount,
    BudgetPeriod Period,
    DateOnly? StartDate,
    DateOnly? EndDate,
    int? AlertThreshold,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed class SaveBudgetRequest
{
    [Required]
    public Guid CategoryId { get; set; }

    [Range(0, double.MaxValue)]
    public decimal AllocatedAmount { get; set; }

    [Required]
    public BudgetPeriod Period { get; set; }

    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    [Range(1, 100)]
    public int? AlertThreshold { get; set; }

    public bool IsActive { get; set; } = true;
}
