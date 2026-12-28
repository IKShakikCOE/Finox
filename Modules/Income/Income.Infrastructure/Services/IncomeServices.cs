using Finox.Shared.Domain;
using Income.Application.DTOs;
using Income.Application.Interfaces;
using Income.Domain;
using Income.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Income.Infrastructure.Services;

public sealed class IncomeRecordService : IIncomeRecordService
{
    private readonly IncomeDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IIdGenerator _idGen;

    public IncomeRecordService(IncomeDbContext db, ICurrentUser user, IIdGenerator idGen)
    {
        _db = db;
        _user = user;
        _idGen = idGen;
    }

    public async Task<IReadOnlyList<IncomeRecordDto>> ListAsync(
        short? fiscalYear, IncomeCategory? category, CancellationToken ct)
    {
        var query = _db.IncomeRecords.AsNoTracking();
        if (fiscalYear.HasValue) query = query.Where(x => x.FiscalYear == fiscalYear.Value);
        if (category.HasValue) query = query.Where(x => x.Category == category.Value);

        return await query
            .OrderByDescending(x => x.FiscalYear)
            .ThenByDescending(x => x.Month)
            .ThenByDescending(x => x.CreatedAt)
            .Select(x => new IncomeRecordDto(
                x.Id, x.Category, x.SubType, x.Title, x.Institution, x.Description,
                x.Amount, x.MonthlyAmount, x.PrincipalAmount, x.InterestRate,
                x.Frequency, x.FiscalYear, x.Month, x.PeriodLabel, x.Status,
                x.TaxExempt, x.Notes, x.LinkedEmploymentId, x.Currency,
                x.ExchangeRate, x.BdtEquivalent, x.CreatedAt, x.UpdatedAt))
            .ToListAsync(ct);
    }

    public async Task<IncomeRecordDto> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var dto = await _db.IncomeRecords.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new IncomeRecordDto(
                x.Id, x.Category, x.SubType, x.Title, x.Institution, x.Description,
                x.Amount, x.MonthlyAmount, x.PrincipalAmount, x.InterestRate,
                x.Frequency, x.FiscalYear, x.Month, x.PeriodLabel, x.Status,
                x.TaxExempt, x.Notes, x.LinkedEmploymentId, x.Currency,
                x.ExchangeRate, x.BdtEquivalent, x.CreatedAt, x.UpdatedAt))
            .FirstOrDefaultAsync(ct);

        return dto ?? throw new NotFoundException($"Income record '{id}' was not found.");
    }

    public async Task<IncomeRecordDto> CreateAsync(SaveIncomeRecordRequest request, CancellationToken ct)
    {
        await ValidateEmploymentLinkAsync(request.LinkedEmploymentId, ct);

        var currency = NormalizeCurrency(request.Currency);
        var rate = currency == "BDT" ? 1m : request.ExchangeRate;
        var entity = new IncomeRecord
        {
            Id = _idGen.NewId(),
            OwnerId = _user.Id,
            Category = request.Category,
            SubType = request.SubType.Trim(),
            Title = request.Title.Trim(),
            Institution = request.Institution?.Trim(),
            Description = request.Description?.Trim(),
            Amount = decimal.Round(request.Amount, 2),
            MonthlyAmount = request.MonthlyAmount.HasValue ? decimal.Round(request.MonthlyAmount.Value, 2) : null,
            PrincipalAmount = request.PrincipalAmount.HasValue ? decimal.Round(request.PrincipalAmount.Value, 2) : null,
            InterestRate = request.InterestRate.HasValue ? decimal.Round(request.InterestRate.Value, 3) : null,
            Frequency = request.Frequency,
            FiscalYear = request.FiscalYear,
            Month = request.Month,
            PeriodLabel = request.PeriodLabel?.Trim(),
            Status = request.Status,
            TaxExempt = request.TaxExempt,
            Notes = request.Notes?.Trim(),
            LinkedEmploymentId = request.LinkedEmploymentId,
            Currency = currency,
            ExchangeRate = decimal.Round(rate, 6),
            BdtEquivalent = decimal.Round(request.Amount * rate, 2),
            CreatedAt = DateTime.UtcNow
        };

        _db.IncomeRecords.Add(entity);
        await _db.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task<IncomeRecordDto> UpdateAsync(Guid id, SaveIncomeRecordRequest request, CancellationToken ct)
    {
        var existing = await _db.IncomeRecords.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException($"Income record '{id}' was not found.");

        await ValidateEmploymentLinkAsync(request.LinkedEmploymentId, ct);

        var currency = NormalizeCurrency(request.Currency);
        var rate = currency == "BDT" ? 1m : request.ExchangeRate;

        existing.Category = request.Category;
        existing.SubType = request.SubType.Trim();
        existing.Title = request.Title.Trim();
        existing.Institution = request.Institution?.Trim();
        existing.Description = request.Description?.Trim();
        existing.Amount = decimal.Round(request.Amount, 2);
        existing.MonthlyAmount = request.MonthlyAmount.HasValue ? decimal.Round(request.MonthlyAmount.Value, 2) : null;
        existing.PrincipalAmount = request.PrincipalAmount.HasValue ? decimal.Round(request.PrincipalAmount.Value, 2) : null;
        existing.InterestRate = request.InterestRate.HasValue ? decimal.Round(request.InterestRate.Value, 3) : null;
        existing.Frequency = request.Frequency;
        existing.FiscalYear = request.FiscalYear;
        existing.Month = request.Month;
        existing.PeriodLabel = request.PeriodLabel?.Trim();
        existing.Status = request.Status;
        existing.TaxExempt = request.TaxExempt;
        existing.Notes = request.Notes?.Trim();
        existing.LinkedEmploymentId = request.LinkedEmploymentId;
        existing.Currency = currency;
        existing.ExchangeRate = decimal.Round(rate, 6);
        existing.BdtEquivalent = decimal.Round(request.Amount * rate, 2);
        existing.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return ToDto(existing);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var existing = await _db.IncomeRecords.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException($"Income record '{id}' was not found.");

        existing.DeletedAt = DateTime.UtcNow;
        existing.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    private async Task ValidateEmploymentLinkAsync(Guid? employmentId, CancellationToken ct)
    {
        if (!employmentId.HasValue) return;
        var exists = await _db.EmploymentHistories.AnyAsync(e => e.Id == employmentId.Value, ct);
        if (!exists) throw new ValidationException($"Employment history '{employmentId}' was not found.");
    }

    private static string NormalizeCurrency(string? currency)
    {
        var c = string.IsNullOrWhiteSpace(currency) ? "BDT" : currency.Trim().ToUpperInvariant();
        if (c.Length != 3) throw new ValidationException("Currency must be a 3-letter ISO-4217 code.");
        return c;
    }

    private static IncomeRecordDto ToDto(IncomeRecord x) => new(
        x.Id, x.Category, x.SubType, x.Title, x.Institution, x.Description,
        x.Amount, x.MonthlyAmount, x.PrincipalAmount, x.InterestRate,
        x.Frequency, x.FiscalYear, x.Month, x.PeriodLabel, x.Status,
        x.TaxExempt, x.Notes, x.LinkedEmploymentId, x.Currency,
        x.ExchangeRate, x.BdtEquivalent, x.CreatedAt, x.UpdatedAt);
}

public sealed class EmploymentHistoryService : IEmploymentHistoryService
{
    private readonly IncomeDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IIdGenerator _idGen;

    public EmploymentHistoryService(IncomeDbContext db, ICurrentUser user, IIdGenerator idGen)
    {
        _db = db;
        _user = user;
        _idGen = idGen;
    }

    public async Task<IReadOnlyList<EmploymentHistoryDto>> ListAsync(CancellationToken ct)
    {
        var rows = await _db.EmploymentHistories.AsNoTracking()
            .Include(x => x.SalaryPhases.OrderBy(p => p.SortOrder))
            .OrderByDescending(x => x.StartDate)
            .ToListAsync(ct);

        return rows.Select(ToDto).ToList();
    }

    public async Task<EmploymentHistoryDto> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var row = await _db.EmploymentHistories.AsNoTracking()
            .Include(x => x.SalaryPhases.OrderBy(p => p.SortOrder))
            .FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException($"Employment history '{id}' was not found.");

        return ToDto(row);
    }

    public async Task<EmploymentHistoryDto> CreateAsync(SaveEmploymentHistoryRequest request, CancellationToken ct)
    {
        ValidateDates(request.StartDate, request.EndDate);

        var entity = new EmploymentHistory
        {
            Id = _idGen.NewId(),
            OwnerId = _user.Id,
            CompanyName = request.CompanyName.Trim(),
            Location = request.Location?.Trim(),
            Position = request.Position?.Trim(),
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            StartSalary = decimal.Round(request.StartSalary, 2),
            FinalSalary = decimal.Round(request.FinalSalary, 2),
            TotalEarnedOverride = request.TotalEarnedOverride.HasValue ? decimal.Round(request.TotalEarnedOverride.Value, 2) : null,
            Notes = request.Notes?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        for (var i = 0; i < request.SalaryPhases.Count; i++)
        {
            var p = request.SalaryPhases[i];
            entity.SalaryPhases.Add(new EmploymentSalaryPhase
            {
                Id = _idGen.NewId(),
                OwnerId = _user.Id,
                EmploymentId = entity.Id,
                MonthlySalary = decimal.Round(p.MonthlySalary, 2),
                Months = p.Months,
                PeriodLabel = p.PeriodLabel?.Trim(),
                SortOrder = p.SortOrder > 0 ? p.SortOrder : i,
                CreatedAt = DateTime.UtcNow
            });
        }

        _db.EmploymentHistories.Add(entity);
        await _db.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task<EmploymentHistoryDto> UpdateAsync(Guid id, SaveEmploymentHistoryRequest request, CancellationToken ct)
    {
        ValidateDates(request.StartDate, request.EndDate);

        var existing = await _db.EmploymentHistories
            .Include(x => x.SalaryPhases)
            .FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException($"Employment history '{id}' was not found.");

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        existing.CompanyName = request.CompanyName.Trim();
        existing.Location = request.Location?.Trim();
        existing.Position = request.Position?.Trim();
        existing.StartDate = request.StartDate;
        existing.EndDate = request.EndDate;
        existing.StartSalary = decimal.Round(request.StartSalary, 2);
        existing.FinalSalary = decimal.Round(request.FinalSalary, 2);
        existing.TotalEarnedOverride = request.TotalEarnedOverride.HasValue ? decimal.Round(request.TotalEarnedOverride.Value, 2) : null;
        existing.Notes = request.Notes?.Trim();
        existing.UpdatedAt = DateTime.UtcNow;

        _db.EmploymentSalaryPhases.RemoveRange(existing.SalaryPhases);
        existing.SalaryPhases.Clear();

        for (var i = 0; i < request.SalaryPhases.Count; i++)
        {
            var p = request.SalaryPhases[i];
            _db.EmploymentSalaryPhases.Add(new EmploymentSalaryPhase
            {
                Id = _idGen.NewId(),
                OwnerId = _user.Id,
                EmploymentId = existing.Id,
                MonthlySalary = decimal.Round(p.MonthlySalary, 2),
                Months = p.Months,
                PeriodLabel = p.PeriodLabel?.Trim(),
                SortOrder = p.SortOrder > 0 ? p.SortOrder : i,
                CreatedAt = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var reloaded = await _db.EmploymentHistories.AsNoTracking()
            .Include(x => x.SalaryPhases.OrderBy(p => p.SortOrder))
            .FirstAsync(x => x.Id == id, ct);

        return ToDto(reloaded);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var existing = await _db.EmploymentHistories.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException($"Employment history '{id}' was not found.");

        _db.EmploymentHistories.Remove(existing);
        await _db.SaveChangesAsync(ct);
    }

    private static void ValidateDates(DateOnly start, DateOnly? end)
    {
        if (end.HasValue && end.Value < start)
            throw new ValidationException("EndDate cannot be earlier than StartDate.");
    }

    private static EmploymentHistoryDto ToDto(EmploymentHistory x)
    {
        var phases = x.SalaryPhases
            .OrderBy(p => p.SortOrder)
            .Select(p => new SalaryPhaseDto(p.Id, p.MonthlySalary, p.Months, p.PeriodLabel, p.SortOrder))
            .ToList();

        var computed = phases.Sum(p => p.MonthlySalary * p.Months);
        var totalEarned = x.TotalEarnedOverride ?? computed;

        return new EmploymentHistoryDto(
            x.Id, x.CompanyName, x.Location, x.Position, x.StartDate, x.EndDate,
            x.StartSalary, x.FinalSalary, totalEarned, x.TotalEarnedOverride,
            x.Notes, phases, x.CreatedAt, x.UpdatedAt);
    }
}

public sealed class SalaryBreakdownService : ISalaryBreakdownService
{
    private readonly IncomeDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IIdGenerator _idGen;

    public SalaryBreakdownService(IncomeDbContext db, ICurrentUser user, IIdGenerator idGen)
    {
        _db = db;
        _user = user;
        _idGen = idGen;
    }

    public async Task<IReadOnlyList<SalaryBreakdownProfileDto>> ListAsync(CancellationToken ct)
    {
        var rows = await _db.SalaryBreakdownProfiles.AsNoTracking()
            .OrderByDescending(x => x.IsCurrent)
            .ThenByDescending(x => x.EffectiveFrom)
            .ToListAsync(ct);

        return rows.Select(ToDto).ToList();
    }

    public async Task<SalaryBreakdownProfileDto?> GetCurrentAsync(CancellationToken ct)
    {
        var row = await _db.SalaryBreakdownProfiles.AsNoTracking()
            .FirstOrDefaultAsync(x => x.IsCurrent, ct);

        return row is null ? null : ToDto(row);
    }

    public async Task<SalaryBreakdownProfileDto> CreateAsync(SaveSalaryBreakdownRequest request, CancellationToken ct)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        if (request.IsCurrent)
        {
            await _db.SalaryBreakdownProfiles
                .Where(x => x.IsCurrent)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.IsCurrent, false), ct);
        }

        var entity = new SalaryBreakdownProfile
        {
            Id = _idGen.NewId(),
            OwnerId = _user.Id,
            EffectiveFrom = request.EffectiveFrom,
            BasicSalary = decimal.Round(request.BasicSalary, 2),
            HouseRent = decimal.Round(request.HouseRent, 2),
            MedicalAllowance = decimal.Round(request.MedicalAllowance, 2),
            ConveyanceAllowance = decimal.Round(request.ConveyanceAllowance, 2),
            FestivalBonus = decimal.Round(request.FestivalBonus, 2),
            ProvidentFundDeduction = decimal.Round(request.ProvidentFundDeduction, 2),
            IsCurrent = request.IsCurrent,
            CreatedAt = DateTime.UtcNow
        };

        _db.SalaryBreakdownProfiles.Add(entity);
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return ToDto(entity);
    }

    public async Task<SalaryBreakdownProfileDto> UpdateAsync(Guid id, SaveSalaryBreakdownRequest request, CancellationToken ct)
    {
        var existing = await _db.SalaryBreakdownProfiles.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException($"Salary breakdown profile '{id}' was not found.");

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        if (request.IsCurrent && !existing.IsCurrent)
        {
            await _db.SalaryBreakdownProfiles
                .Where(x => x.IsCurrent && x.Id != id)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.IsCurrent, false), ct);
        }

        existing.EffectiveFrom = request.EffectiveFrom;
        existing.BasicSalary = decimal.Round(request.BasicSalary, 2);
        existing.HouseRent = decimal.Round(request.HouseRent, 2);
        existing.MedicalAllowance = decimal.Round(request.MedicalAllowance, 2);
        existing.ConveyanceAllowance = decimal.Round(request.ConveyanceAllowance, 2);
        existing.FestivalBonus = decimal.Round(request.FestivalBonus, 2);
        existing.ProvidentFundDeduction = decimal.Round(request.ProvidentFundDeduction, 2);
        existing.IsCurrent = request.IsCurrent;
        existing.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return ToDto(existing);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var existing = await _db.SalaryBreakdownProfiles.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException($"Salary breakdown profile '{id}' was not found.");

        _db.SalaryBreakdownProfiles.Remove(existing);
        await _db.SaveChangesAsync(ct);
    }

    private static SalaryBreakdownProfileDto ToDto(SalaryBreakdownProfile x)
    {
        var gross = x.BasicSalary + x.HouseRent + x.MedicalAllowance + x.ConveyanceAllowance;
        var net = gross - x.ProvidentFundDeduction;
        return new SalaryBreakdownProfileDto(
            x.Id, x.EffectiveFrom, x.BasicSalary, x.HouseRent, x.MedicalAllowance,
            x.ConveyanceAllowance, x.FestivalBonus, x.ProvidentFundDeduction,
            gross, net, x.IsCurrent, x.CreatedAt, x.UpdatedAt);
    }
}
