using System.ComponentModel.DataAnnotations;
using Tracker.Domain;

namespace Tracker.Application.DTOs.Accounts;

public sealed record AccountDto(
    Guid Id,
    string Name,
    AccountType Type,
    decimal Balance,
    string Currency,
    string? Icon,
    string? Color,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed class CreateAccountRequest
{
    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public AccountType Type { get; set; }

    public decimal Balance { get; set; }

    [StringLength(3, MinimumLength = 3)]
    public string Currency { get; set; } = "BDT";

    [MaxLength(80)]
    public string? Icon { get; set; }

    [MaxLength(32)]
    public string? Color { get; set; }
}

public sealed class UpdateAccountRequest
{
    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public AccountType Type { get; set; }

    [StringLength(3, MinimumLength = 3)]
    public string? Currency { get; set; }

    [MaxLength(80)]
    public string? Icon { get; set; }

    [MaxLength(32)]
    public string? Color { get; set; }

    public bool IsActive { get; set; } = true;
}
