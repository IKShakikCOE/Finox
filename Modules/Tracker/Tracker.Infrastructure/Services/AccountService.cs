using Finox.Shared.Application;
using Finox.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using Tracker.Application;
using Tracker.Application.DTOs.Accounts;
using Tracker.Domain;
using Tracker.Infrastructure.Persistence;

namespace Tracker.Infrastructure.Services;

public sealed class AccountService : IAccountService
{
    private readonly TrackerDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IIdGenerator _idGen;

    public AccountService(TrackerDbContext db, ICurrentUser currentUser, IIdGenerator idGen)
    {
        _db = db;
        _currentUser = currentUser;
        _idGen = idGen;
    }

    public async Task<IReadOnlyList<AccountDto>> ListAsync(CancellationToken ct)
        => await _db.Accounts.AsNoTracking()
            .OrderByDescending(a => a.IsActive)
            .ThenBy(a => a.Name)
            .Select(a => new AccountDto(
                a.Id, a.Name, a.Type, a.Balance, a.Currency,
                a.Icon, a.Color, a.IsActive, a.CreatedAt, a.UpdatedAt))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<LookupDto>> LookupAsync(CancellationToken ct)
        => await _db.Accounts.AsNoTracking()
            .Where(a => a.IsActive)
            .OrderBy(a => a.Name)
            .Select(a => new LookupDto(a.Id, a.Name))
            .ToListAsync(ct);

    public async Task<AccountDto> GetByIdAsync(Guid id, CancellationToken ct)
        => await _db.Accounts.AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new AccountDto(
                a.Id, a.Name, a.Type, a.Balance, a.Currency,
                a.Icon, a.Color, a.IsActive, a.CreatedAt, a.UpdatedAt))
            .FirstOrDefaultAsync(ct)
           ?? throw new NotFoundException($"No Account with id '{id}' was found.");

    public async Task<AccountDto> CreateAsync(CreateAccountRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw ValidationException.ForField("name", "Account name is required.");

        var currency = MoneyHelper.NormalizeCurrency(request.Currency);

        var entity = new Account
        {
            Id = _idGen.NewId(),
            OwnerId = _currentUser.Id,
            Name = name,
            Type = request.Type,
            Balance = MoneyHelper.RoundMoney(request.Balance),
            Currency = currency,
            Icon = request.Icon?.Trim(),
            Color = request.Color?.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _db.Accounts.Add(entity);
        await _db.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task<AccountDto> UpdateAsync(Guid id, UpdateAccountRequest request, CancellationToken ct)
    {
        var existing = await _db.Accounts.FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundException($"No Account with id '{id}' was found.");

        var name = request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw ValidationException.ForField("name", "Account name is required.");

        // Balance is immutable via PUT and mutated strictly via atomic ledger transactions.
        existing.Name = name;
        existing.Type = request.Type;
        existing.Currency = string.IsNullOrWhiteSpace(request.Currency)
            ? existing.Currency
            : MoneyHelper.NormalizeCurrency(request.Currency);
        existing.Icon = request.Icon?.Trim();
        existing.Color = request.Color?.Trim();
        existing.IsActive = request.IsActive;
        existing.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Map(existing);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var existing = await _db.Accounts.FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundException($"No Account with id '{id}' was found.");

        _db.Accounts.Remove(existing);
        await _db.SaveChangesAsync(ct);
    }

    public async Task BulkDeleteAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return;
        var owned = await _db.Accounts.Where(a => ids.Contains(a.Id)).ToListAsync(ct);
        if (owned.Count == 0) return;
        _db.Accounts.RemoveRange(owned);
        await _db.SaveChangesAsync(ct);
    }

    private static AccountDto Map(Account a) => new(
        a.Id, a.Name, a.Type, a.Balance, a.Currency,
        a.Icon, a.Color, a.IsActive, a.CreatedAt, a.UpdatedAt);
}
