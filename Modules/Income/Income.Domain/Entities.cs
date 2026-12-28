using Finox.Shared.Domain;

namespace Income.Domain;

/// <summary>Recorded income item scoped to a fiscal year and optional calendar month (1–12).</summary>
public sealed class IncomeRecord : IOwnedEntity
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; }

    public IncomeCategory Category { get; set; }
    public string SubType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Institution { get; set; }
    public string? Description { get; set; }

    public decimal Amount { get; set; }
    public decimal? MonthlyAmount { get; set; }
    public decimal? PrincipalAmount { get; set; }
    public decimal? InterestRate { get; set; }

    public IncomeFrequency Frequency { get; set; }
    public short FiscalYear { get; set; }
    public short? Month { get; set; } // 1..12
    public string? PeriodLabel { get; set; }
    public IncomeStatus Status { get; set; } = IncomeStatus.ACTIVE;
    public bool TaxExempt { get; set; }
    public string? Notes { get; set; }

    public Guid? LinkedEmploymentId { get; set; }
    public EmploymentHistory? LinkedEmployment { get; set; }

    public string Currency { get; set; } = "BDT";
    public decimal ExchangeRate { get; set; } = 1m;
    public decimal BdtEquivalent { get; set; }

    public DateTime? DeletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>Career job record; <c>EndDate == null</c> represents current employment.</summary>
public sealed class EmploymentHistory : IOwnedEntity
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; }

    public string CompanyName { get; set; } = string.Empty;
    public string? Location { get; set; }
    public string? Position { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public decimal StartSalary { get; set; }
    public decimal FinalSalary { get; set; }
    public decimal? TotalEarnedOverride { get; set; }
    public string? Notes { get; set; }

    public ICollection<EmploymentSalaryPhase> SalaryPhases { get; set; } = new List<EmploymentSalaryPhase>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>Normalized salary progression phase belonging to an <see cref="EmploymentHistory"/>.</summary>
public sealed class EmploymentSalaryPhase : IOwnedEntity
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; }

    public Guid EmploymentId { get; set; }
    public EmploymentHistory? Employment { get; set; }

    public decimal MonthlySalary { get; set; }
    public int Months { get; set; }
    public string? PeriodLabel { get; set; }
    public int SortOrder { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>User's persisted Salary Planner breakdown profile (at most one <c>IsCurrent = true</c> per user).</summary>
public sealed class SalaryBreakdownProfile : IOwnedEntity
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; }

    public DateOnly EffectiveFrom { get; set; }
    public decimal BasicSalary { get; set; }
    public decimal HouseRent { get; set; }
    public decimal MedicalAllowance { get; set; }
    public decimal ConveyanceAllowance { get; set; }
    public decimal FestivalBonus { get; set; }
    public decimal ProvidentFundDeduction { get; set; }
    public bool IsCurrent { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
