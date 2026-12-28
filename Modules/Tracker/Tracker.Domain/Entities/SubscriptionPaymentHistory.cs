using System.Text.Json.Serialization;
using Finox.Shared.Domain;

namespace Tracker.Domain;

/// <summary>Payment event mapped to <c>tracker.subscription_payments</c>.</summary>
public sealed class SubscriptionPaymentHistory : IOwnedEntity
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; }

    public Guid SubscriptionId { get; set; }

    [JsonIgnore]
    public Subscription? Subscription { get; set; }

    public DateOnly Date { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "BDT";
    public decimal ExchangeRate { get; set; } = 1m;
    public decimal BdtEquivalent { get; set; }
    public Guid? AccountId { get; set; }
    public Guid? TransactionId { get; set; }
    public string Note { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
