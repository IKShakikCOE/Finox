using System.ComponentModel.DataAnnotations;
using Income.Domain;

namespace Income.Application.DTOs;

public sealed record IncomeRecordDto(
    Guid Id,
    IncomeCategory Category,
    string SubType,
    string Title,
    string? Institution,
    string? Description,
    decimal Amount,
    decimal? MonthlyAmount,
    decimal? PrincipalAmount,
    decimal? InterestRate,
    IncomeFrequency Frequency,
    short FiscalYear,
    short? Month,
    string? PeriodLabel,
    IncomeStatus Status,
    bool TaxExempt,
    string? Notes,
    Guid? LinkedEmploymentId,
    string Currency,
    decimal ExchangeRate,
    decimal BdtEquivalent,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed class SaveIncomeRecordRequest
{
    [Required]
    public IncomeCategory Category { get; set; }

    [Required, MaxLength(80)]
    public string SubType { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(150)]
    public string? Institution { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Range(0, double.MaxValue)]
    public decimal Amount { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? MonthlyAmount { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? PrincipalAmount { get; set; }

    [Range(0, 1000)]
    public decimal? InterestRate { get; set; }

    [Required]
    public IncomeFrequency Frequency { get; set; }

    [Range(1971, 2200)]
    public short FiscalYear { get; set; }

    [Range(1, 12)]
    public short? Month { get; set; }

    [MaxLength(100)]
    public string? PeriodLabel { get; set; }

    public IncomeStatus Status { get; set; } = IncomeStatus.ACTIVE;
    public bool TaxExempt { get; set; }

    [MaxLength(2000)]
    public string? Notes { get; set; }

    public Guid? LinkedEmploymentId { get; set; }

    [StringLength(3, MinimumLength = 3)]
    public string Currency { get; set; } = "BDT";

    [Range(0.000001, double.MaxValue)]
    public decimal ExchangeRate { get; set; } = 1m;
}

public sealed record SalaryPhaseDto(
    Guid Id,
    decimal MonthlySalary,
    int Months,
    string? PeriodLabel,
    int SortOrder);

public sealed record EmploymentHistoryDto(
    Guid Id,
    string CompanyName,
    string? Location,
    string? Position,
    DateOnly StartDate,
    DateOnly? EndDate,
    decimal StartSalary,
    decimal FinalSalary,
    decimal TotalEarned,
    decimal? TotalEarnedOverride,
    string? Notes,
    IReadOnlyList<SalaryPhaseDto> SalaryPhases,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed class SaveSalaryPhaseRequest
{
    [Range(0.01, double.MaxValue)]
    public decimal MonthlySalary { get; set; }

    [Range(1, 1200)]
    public int Months { get; set; }

    [MaxLength(100)]
    public string? PeriodLabel { get; set; }

    [Range(0, 1000)]
    public int SortOrder { get; set; }
}

public sealed class SaveEmploymentHistoryRequest
{
    [Required, MaxLength(200)]
    public string CompanyName { get; set; } = string.Empty;

    [MaxLength(150)]
    public string? Location { get; set; }

    [MaxLength(150)]
    public string? Position { get; set; }

    [Required]
    public DateOnly StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    [Range(0, double.MaxValue)]
    public decimal StartSalary { get; set; }

    [Range(0, double.MaxValue)]
    public decimal FinalSalary { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? TotalEarnedOverride { get; set; }

    [MaxLength(2000)]
    public string? Notes { get; set; }

    public List<SaveSalaryPhaseRequest> SalaryPhases { get; set; } = new();
}

public sealed record SalaryBreakdownProfileDto(
    Guid Id,
    DateOnly EffectiveFrom,
    decimal BasicSalary,
    decimal HouseRent,
    decimal MedicalAllowance,
    decimal ConveyanceAllowance,
    decimal FestivalBonus,
    decimal ProvidentFundDeduction,
    decimal GrossMonthly,
    decimal NetMonthly,
    bool IsCurrent,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed class SaveSalaryBreakdownRequest
{
    [Required]
    public DateOnly EffectiveFrom { get; set; }

    [Range(0, double.MaxValue)]
    public decimal BasicSalary { get; set; }

    [Range(0, double.MaxValue)]
    public decimal HouseRent { get; set; }

    [Range(0, double.MaxValue)]
    public decimal MedicalAllowance { get; set; }

    [Range(0, double.MaxValue)]
    public decimal ConveyanceAllowance { get; set; }

    [Range(0, double.MaxValue)]
    public decimal FestivalBonus { get; set; }

    [Range(0, double.MaxValue)]
    public decimal ProvidentFundDeduction { get; set; }

    public bool IsCurrent { get; set; } = true;
}
