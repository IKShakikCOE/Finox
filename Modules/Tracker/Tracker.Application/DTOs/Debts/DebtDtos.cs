using System.ComponentModel.DataAnnotations;
using Tracker.Domain;

namespace Tracker.Application.DTOs.Debts;

public sealed record DebtDto(
    Guid Id,
    DebtType Type,
    string PersonName,
    string? PersonContact,
    decimal Amount,
    decimal SettledAmount,
    DateOnly DueDate,
    DebtStatus Status,
    string? Notes,
    DateOnly CreatedDate);

public sealed record DebtRepaymentDto(
    Guid Id,
    Guid DebtId,
    decimal Amount,
    DateOnly PaymentDate,
    Guid? AccountId,
    Guid? TransactionId,
    string? Note,
    DateTime CreatedAt);

public sealed class CreateDebtRequest
{
    [Required]
    public DebtType Type { get; set; }

    [Required, MaxLength(150)]
    public string PersonName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? PersonContact { get; set; }

    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }

    [Required]
    public DateOnly DueDate { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }
}

public sealed class UpdateDebtRequest
{
    [Required]
    public DebtType Type { get; set; }

    [Required, MaxLength(150)]
    public string PersonName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? PersonContact { get; set; }

    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }

    [Required]
    public DateOnly DueDate { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }
}

public sealed class SettleDebtRequest
{
    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }

    public DateOnly? PaymentDate { get; set; }
    public Guid? AccountId { get; set; }
    public Guid? TransactionId { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }
}
