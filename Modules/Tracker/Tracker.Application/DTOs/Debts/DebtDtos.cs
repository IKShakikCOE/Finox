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
    DateOnly CreatedDate
);

public sealed class CreateDebtRequest
{
    [Required]
    public DebtType Type { get; set; }

    [Required]
    [MaxLength(150)]
    public string PersonName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? PersonContact { get; set; }

    [Range(typeof(decimal), "0.01", "999999999999.99", ErrorMessage = "Amount must be greater than zero.")]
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

    [Required]
    [MaxLength(150)]
    public string PersonName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? PersonContact { get; set; }

    [Range(typeof(decimal), "0.01", "999999999999.99", ErrorMessage = "Amount must be greater than zero.")]
    public decimal Amount { get; set; }

    [Required]
    public DateOnly DueDate { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }
}

public sealed class SettleDebtRequest
{
    [Range(typeof(decimal), "0.01", "999999999999.99", ErrorMessage = "Repayment amount must be greater than zero.")]
    public decimal Amount { get; set; }
}
