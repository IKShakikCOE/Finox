using System.ComponentModel.DataAnnotations;
using Tracker.Domain;

namespace Tracker.Application.DTOs.Subscriptions;

public sealed record SubscriptionPaymentDto(
    Guid Id,
    Guid SubscriptionId,
    DateOnly Date,
    decimal Amount,
    string Currency,
    decimal ExchangeRate,
    decimal BdtEquivalent,
    Guid? AccountId,
    Guid? TransactionId,
    string Note,
    DateTime CreatedAt);

public sealed record SubscriptionDto(
    Guid Id,
    string Name,
    string? Provider,
    string? Plan,
    Guid? CategoryId,
    Guid? AccountId,
    BillingCycle BillingCycle,
    decimal PriceAmount,
    string Currency,
    decimal ExchangeRate,
    decimal BdtEquivalent,
    DateOnly? StartDate,
    DateOnly NextBillingDate,
    int DaysRemaining,
    int? ReminderDays,
    string? ProviderUrl,
    string? Remarks,
    bool AutoRenew,
    SubscriptionStatus Status,
    string IconClass,
    string ColorHex,
    IReadOnlyList<SubscriptionPaymentDto> History,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed class SaveSubscriptionRequest
{
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(150)]
    public string? Provider { get; set; }

    [MaxLength(100)]
    public string? Plan { get; set; }

    public Guid? CategoryId { get; set; }
    public Guid? AccountId { get; set; }

    [Required]
    public BillingCycle BillingCycle { get; set; }

    [Range(0.01, double.MaxValue)]
    public decimal PriceAmount { get; set; }

    [StringLength(3, MinimumLength = 3)]
    public string Currency { get; set; } = "BDT";

    public decimal ExchangeRate { get; set; } = 1m;
    public DateOnly? StartDate { get; set; }

    [Required]
    public DateOnly NextBillingDate { get; set; }

    [Range(0, 365)]
    public int? ReminderDays { get; set; }

    [MaxLength(500)]
    public string? ProviderUrl { get; set; }

    [MaxLength(1000)]
    public string? Remarks { get; set; }

    public bool AutoRenew { get; set; } = true;
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.ACTIVE;

    [MaxLength(80)]
    public string IconClass { get; set; } = string.Empty;

    [MaxLength(32)]
    public string ColorHex { get; set; } = string.Empty;
}

public sealed class RecordSubscriptionPaymentRequest
{
    public DateOnly? Date { get; set; }

    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }

    [StringLength(3, MinimumLength = 3)]
    public string? Currency { get; set; }

    public decimal ExchangeRate { get; set; } = 1m;
    public Guid? AccountId { get; set; }
    public Guid? TransactionId { get; set; }

    [MaxLength(500)]
    public string Note { get; set; } = string.Empty;
}
