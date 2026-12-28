using Finox.Shared.Domain;

namespace Tracker.Domain;

/// <summary>
/// Tracks money lent to or borrowed from another person with repayment status
/// maintained strictly on the server.
/// </summary>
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

    public DateOnly CreatedDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
