using Finox.Shared.Domain;

namespace Tracker.Domain;

public sealed class Subscription : IOwnedEntity
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Provider { get; set; }
    public string? Plan { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? AccountId { get; set; }
    public BillingCycle BillingCycle { get; set; }
    public decimal PriceAmount { get; set; }
    public string Currency { get; set; } = "BDT";
    public decimal ExchangeRate { get; set; } = 1m;
    public decimal BdtEquivalent { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly NextBillingDate { get; set; }
    public int? ReminderDays { get; set; }
    public string? ProviderUrl { get; set; }
    public string? Remarks { get; set; }
    public bool AutoRenew { get; set; } = true;
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.ACTIVE;
    public string IconClass { get; set; } = string.Empty;
    public string ColorHex { get; set; } = string.Empty;

    public ICollection<SubscriptionPaymentHistory> History { get; set; } = new List<SubscriptionPaymentHistory>();

    public DateTime? DeletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
