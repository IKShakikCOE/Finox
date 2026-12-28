using Finox.Shared.Domain;

namespace Tracker.Domain;

/// <summary>Recurring rule mapped to <c>tracker.recurring_transaction_rules</c>.</summary>
public sealed class RecurringRule : IOwnedEntity
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; }

    public string Title { get; set; } = string.Empty;
    public FlowType Type { get; set; }
    public RecurringFrequency Frequency { get; set; }
    public decimal Amount { get; set; }
    public Guid? AccountId { get; set; }
    public Guid? CategoryId { get; set; }
    public DateOnly NextExecutionDate { get; set; }
    public bool AutoPost { get; set; }
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
