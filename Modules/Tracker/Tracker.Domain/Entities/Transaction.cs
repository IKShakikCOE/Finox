using Finox.Shared.Domain;

namespace Tracker.Domain;

/// <summary>Financial ledger entry mapped to <c>tracker.ledger_transactions</c>.</summary>
public sealed class Transaction : IOwnedEntity
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; }

    public string Title { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public FlowType Type { get; set; }
    public DateOnly Date { get; set; }

    public Guid? CategoryId { get; set; }
    public Category? Category { get; set; }

    public Guid? AccountId { get; set; }
    public Account? Account { get; set; }

    public Guid? ToAccountId { get; set; }

    public string Currency { get; set; } = "BDT";
    public decimal ExchangeRate { get; set; } = 1m;
    public decimal BdtEquivalent { get; set; }

    public PaymentMethod? PaymentMethod { get; set; }
    public string? Remarks { get; set; }

    public bool IsRecurring { get; set; }
    public RecurringFrequency? RecurringFrequency { get; set; }

    public Guid? RecurringRuleId { get; set; }
    public Guid? SubscriptionId { get; set; }
    public Guid? GoalId { get; set; }
    public Guid? DebtId { get; set; }

    public DateTime? DeletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
