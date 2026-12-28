using Bank.Application.DTOs;
using Bank.Application.Interfaces;
using Bank.Infrastructure.Persistence;
using Finox.Shared.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bank.Infrastructure.Services;

public sealed class BankService : IBankService
{
    private readonly BankDbContext _db;

    public BankService(BankDbContext db) => _db = db;

    public async Task<IReadOnlyList<BankDto>> GetBanksAsync(CancellationToken ct)
        => await _db.Banks.AsNoTracking()
            .OrderBy(b => b.Name)
            .Select(b => new BankDto(b.Id, b.Name, b.Logo))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<BankProductDto>> GetProductsAsync(string? category, Guid? bankId, CancellationToken ct)
    {
        var query = _db.BankProducts.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(p => p.Category == category);
        if (bankId.HasValue) query = query.Where(p => p.BankId == bankId.Value);

        return await query
            .OrderBy(p => p.BankName)
            .ThenBy(p => p.Name)
            .Select(p => new BankProductDto(
                p.Id, p.BankId, p.BankName, p.Category, p.Name,
                p.InterestRate, p.MinDeposit, p.Tenure, p.Features, p.Eligibility))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<BankProfileDto>> GetProfilesAsync(CancellationToken ct)
        => await _db.BankProfiles.AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new BankProfileDto(
                p.Id, p.BankId, p.Name, p.Type, p.Established,
                p.AuthorizedCapital, p.PaidUpCapital, p.TotalAssets,
                p.Branches, p.AtmBooths, p.Employees, p.Chairman, p.Md,
                p.Headquarters, p.SwiftCode, p.Rating, p.RatingAgency,
                p.RiskLevel, p.NplRatio, p.Services, p.DigitalServices, p.Website))
            .ToListAsync(ct);

    public async Task<BankProfileDto> GetProfileByIdAsync(Guid id, CancellationToken ct)
        => await _db.BankProfiles.AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new BankProfileDto(
                p.Id, p.BankId, p.Name, p.Type, p.Established,
                p.AuthorizedCapital, p.PaidUpCapital, p.TotalAssets,
                p.Branches, p.AtmBooths, p.Employees, p.Chairman, p.Md,
                p.Headquarters, p.SwiftCode, p.Rating, p.RatingAgency,
                p.RiskLevel, p.NplRatio, p.Services, p.DigitalServices, p.Website))
            .FirstOrDefaultAsync(ct)
           ?? throw new NotFoundException($"No bank profile with id '{id}' was found.");
}
