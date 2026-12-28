using Finox.Shared.Domain;

namespace Tracker.Domain;

/// <summary>User's financial account mapped to <c>tracker.financial_accounts</c>.</summary>
public sealed class Account : IOwnedEntity
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; }

    public string Name { get; set; } = string.Empty;
    public AccountType Type { get; set; }
    public decimal Balance { get; set; }
    public string Currency { get; set; } = "BDT";

    public string? Icon { get; set; }
    public string? Color { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
