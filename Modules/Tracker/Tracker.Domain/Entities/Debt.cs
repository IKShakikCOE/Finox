using Finox.Shared.Domain;

namespace Tracker.Domain;

/// <summary>Money lent to or borrowed from another person mapped to <c>tracker.debts</c>.</summary>
public sealed class Debt : IOwnedEntity
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; }

    public DebtType Type { get; set; }
    public string PersonName { get; set; } = string.Empty;
    public string? PersonContact { get; set; }

    public decimal Amount { get; set; }
    public decimal SettledAmount { get; set; }
    public DateOnly DueDate { get; set; }
    public DebtStatus Status { get; set; } = DebtStatus.UNPAID;
    public string? Notes { get; set; }

    public ICollection<DebtRepayment> Repayments { get; set; } = new List<DebtRepayment>();

    public DateTime? DeletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
