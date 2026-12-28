using System.ComponentModel.DataAnnotations;
using Tracker.Domain;

namespace Tracker.Application.DTOs.Transactions;

public sealed record TransactionCategoryRefDto(Guid Id, string Name, string? Icon, string? Color);
public sealed record TransactionAccountRefDto(Guid Id, string Name, AccountType Type, string Currency);

public sealed record TransactionDto(
    Guid Id,
    string Title,
    decimal Amount,
    FlowType Type,
    DateOnly Date,
    Guid? CategoryId,
    TransactionCategoryRefDto? Category,
    Guid? AccountId,
    TransactionAccountRefDto? Account,
    Guid? ToAccountId,
    string Currency,
    decimal ExchangeRate,
    decimal BdtEquivalent,
    PaymentMethod? PaymentMethod,
    string? Remarks,
    bool IsRecurring,
    RecurringFrequency? RecurringFrequency,
    Guid? RecurringRuleId,
    Guid? SubscriptionId,
    Guid? GoalId,
    Guid? DebtId,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed class SaveTransactionRequest
{
    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }

    [Required]
    public FlowType Type { get; set; }

    [Required]
    public DateOnly Date { get; set; }

    public Guid? CategoryId { get; set; }
    public Guid? AccountId { get; set; }
    public Guid? ToAccountId { get; set; }

    [StringLength(3, MinimumLength = 3)]
    public string Currency { get; set; } = "BDT";

    public decimal ExchangeRate { get; set; } = 1m;
    public PaymentMethod? PaymentMethod { get; set; }

    [MaxLength(1000)]
    public string? Remarks { get; set; }

    public bool IsRecurring { get; set; }
    public RecurringFrequency? RecurringFrequency { get; set; }
    public Guid? RecurringRuleId { get; set; }
    public Guid? SubscriptionId { get; set; }
    public Guid? GoalId { get; set; }
    public Guid? DebtId { get; set; }
}
