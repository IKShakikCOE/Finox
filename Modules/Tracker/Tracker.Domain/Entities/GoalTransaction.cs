using System.Text.Json.Serialization;
using Finox.Shared.Domain;

namespace Tracker.Domain;

/// <summary>Savings deposit/withdrawal mapped to <c>tracker.goal_contributions</c>.</summary>
public sealed class GoalTransaction : IOwnedEntity
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; }

    public Guid GoalId { get; set; }

    [JsonIgnore]
    public Goal? Goal { get; set; }

    public GoalContributionType Type { get; set; }
    public decimal Amount { get; set; }
    public Guid? AccountId { get; set; }
    public Guid? TransactionId { get; set; }
    public DateOnly Date { get; set; }
    public string Note { get; set; } = string.Empty;
    public decimal BalanceAfter { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
