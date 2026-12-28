using Finox.Shared.Domain;

namespace Tracker.Domain;

/// <summary>Repayment audit event mapped to <c>tracker.debt_repayments</c>.</summary>
public sealed class DebtRepayment : IOwnedEntity
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; }

    public Guid DebtId { get; set; }
    public Debt? Debt { get; set; }

    public decimal Amount { get; set; }
    public DateOnly PaymentDate { get; set; }
    public Guid? AccountId { get; set; }
    public Guid? TransactionId { get; set; }
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
