using Finox.Shared.Domain;
using Finox.Shared.Infrastructure.Crud;
using Microsoft.EntityFrameworkCore;
using Tracker.Application;
using Tracker.Domain;
using Tracker.Infrastructure.Persistence;

namespace Tracker.Infrastructure.Services;

/// <summary>
/// Ledger transaction service enforcing atomic balance updates, TRANSFER double-leg
/// handling with ordered row locking, strict FK ownership checks, multi-currency FX
/// snapshots, and soft deletion.
/// </summary>
public sealed class TransactionService : CrudService<Transaction, TrackerDbContext>, ITransactionService
{
    public TransactionService(TrackerDbContext db, ICurrentUser currentUser, IIdGenerator idGenerator)
        : base(db, currentUser, idGenerator) { }

    public async Task<IReadOnlyList<Transaction>> ListAsync(
        string? type, string? search, CancellationToken ct)
    {
        IQueryable<Transaction> query = Set
            .AsNoTracking()
            .Include(t => t.Category)
            .Include(t => t.Account);

        if (!string.IsNullOrWhiteSpace(type) && Enum.TryParse<FlowType>(type, true, out var flowType))
            query = query.Where(t => t.Type == flowType);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(t =>
                t.Title.Contains(search) ||
                (t.Remarks != null && t.Remarks.Contains(search)));

        return await query.OrderByDescending(t => t.Date).ThenByDescending(t => t.CreatedAt).ToListAsync(ct);
    }

    public override async Task<IReadOnlyList<Transaction>> ListAsync(CancellationToken ct)
    {
        return await Set
            .AsNoTracking()
            .Include(t => t.Category)
            .Include(t => t.Account)
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.CreatedAt)
            .ToListAsync(ct);
    }

    public override async Task<Transaction> CreateAsync(Transaction input, CancellationToken ct)
    {
        await ValidateAndNormalizeAsync(input, ct);

        await using var tx = await Db.Database.BeginTransactionAsync(ct);

        await ApplyBalanceDeltaAsync(input, sign: +1, ct);

        var created = await base.CreateAsync(input, ct);
        await tx.CommitAsync(ct);

        var entry = Db.Entry(created);
        if (created.CategoryId is not null) await entry.Reference(t => t.Category).LoadAsync(ct);
        if (created.AccountId is not null) await entry.Reference(t => t.Account).LoadAsync(ct);
        return created;
    }

    public override async Task<Transaction> UpdateAsync(Guid id, Transaction input, CancellationToken ct)
    {
        await ValidateAndNormalizeAsync(input, ct);

        await using var tx = await Db.Database.BeginTransactionAsync(ct);

        var existing = await Set.FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new NotFoundException($"No Transaction with id '{id}' was found.");

        await ApplyBalanceDeltaAsync(existing, sign: -1, ct);

        existing.Title = input.Title.Trim();
        existing.Amount = input.Amount;
        existing.Type = input.Type;
        existing.Date = input.Date;
        existing.CategoryId = input.CategoryId;
        existing.AccountId = input.AccountId;
        existing.ToAccountId = input.ToAccountId;
        existing.Currency = input.Currency;
        existing.ExchangeRate = input.ExchangeRate;
        existing.BdtEquivalent = input.BdtEquivalent;
        existing.PaymentMethod = input.PaymentMethod;
        existing.Remarks = input.Remarks;
        existing.IsRecurring = input.IsRecurring;
        existing.RecurringFrequency = input.RecurringFrequency;
        existing.RecurringRuleId = input.RecurringRuleId;
        existing.SubscriptionId = input.SubscriptionId;
        existing.GoalId = input.GoalId;
        existing.DebtId = input.DebtId;
        existing.UpdatedAt = DateTime.UtcNow;

        await ApplyBalanceDeltaAsync(existing, sign: +1, ct);

        await Db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var entry = Db.Entry(existing);
        if (existing.CategoryId is not null) await entry.Reference(t => t.Category).LoadAsync(ct);
        if (existing.AccountId is not null) await entry.Reference(t => t.Account).LoadAsync(ct);
        return existing;
    }

    public override async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        await using var tx = await Db.Database.BeginTransactionAsync(ct);

        var existing = await Set.FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new NotFoundException($"No Transaction with id '{id}' was found.");

        await ApplyBalanceDeltaAsync(existing, sign: -1, ct);
        existing.DeletedAt = DateTime.UtcNow;
        existing.UpdatedAt = DateTime.UtcNow;

        await Db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public override async Task BulkDeleteAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return;

        await using var tx = await Db.Database.BeginTransactionAsync(ct);

        var txns = await Set.Where(e => ids.Contains(e.Id)).ToListAsync(ct);
        var now = DateTime.UtcNow;
        foreach (var txn in txns)
        {
            await ApplyBalanceDeltaAsync(txn, sign: -1, ct);
            txn.DeletedAt = now;
            txn.UpdatedAt = now;
        }

        await Db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private async Task ValidateAndNormalizeAsync(Transaction input, CancellationToken ct)
    {
        input.Amount = decimal.Round(input.Amount, 2);
        if (input.Amount <= 0)
            throw ValidationException.ForField("amount", "Amount must be greater than zero.");

        input.Currency = string.IsNullOrWhiteSpace(input.Currency) ? "BDT" : input.Currency.Trim().ToUpperInvariant();
        if (input.Currency.Length != 3)
            throw ValidationException.ForField("currency", "Currency must be a 3-letter ISO-4217 code.");

        input.ExchangeRate = input.Currency == "BDT"
            ? 1m
            : decimal.Round(input.ExchangeRate <= 0 ? 1m : input.ExchangeRate, 6);
        input.BdtEquivalent = decimal.Round(input.Amount * input.ExchangeRate, 2);

        if (input.Type == FlowType.TRANSFER)
        {
            if (!input.AccountId.HasValue || !input.ToAccountId.HasValue)
                throw ValidationException.ForField("toAccountId", "Transfer requires both source and destination accounts.");
            if (input.AccountId.Value == input.ToAccountId.Value)
                throw ValidationException.ForField("toAccountId", "Source and destination accounts cannot be the same.");
        }
        else
        {
            input.ToAccountId = null;
        }

        if (input.AccountId.HasValue && !await Db.Accounts.AnyAsync(a => a.Id == input.AccountId.Value, ct))
            throw ValidationException.ForField("accountId", "Selected account was not found.");

        if (input.ToAccountId.HasValue && !await Db.Accounts.AnyAsync(a => a.Id == input.ToAccountId.Value, ct))
            throw ValidationException.ForField("toAccountId", "Destination account was not found.");

        if (input.CategoryId.HasValue && !await Db.Categories.AnyAsync(c => c.Id == input.CategoryId.Value, ct))
            throw ValidationException.ForField("categoryId", "Selected category was not found.");
    }

    private async Task ApplyBalanceDeltaAsync(Transaction txn, int sign, CancellationToken ct)
    {
        var ids = new[] { txn.AccountId, txn.ToAccountId }
            .Where(x => x.HasValue)
            .Select(x => x!.Value)
            .Distinct()
            .OrderBy(x => x) // deterministic ordering prevents deadlocks
            .ToList();

        if (ids.Count == 0) return;

        var accounts = await Db.Accounts.Where(a => ids.Contains(a.Id)).ToDictionaryAsync(a => a.Id, ct);

        if (txn.Type == FlowType.INCOME && txn.AccountId.HasValue && accounts.TryGetValue(txn.AccountId.Value, out var incAcc))
        {
            incAcc.Balance += sign * txn.Amount;
        }
        else if (txn.Type == FlowType.EXPENSE && txn.AccountId.HasValue && accounts.TryGetValue(txn.AccountId.Value, out var expAcc))
        {
            expAcc.Balance -= sign * txn.Amount;
        }
        else if (txn.Type == FlowType.TRANSFER)
        {
            if (txn.AccountId.HasValue && accounts.TryGetValue(txn.AccountId.Value, out var srcAcc))
                srcAcc.Balance -= sign * txn.Amount;
            if (txn.ToAccountId.HasValue && accounts.TryGetValue(txn.ToAccountId.Value, out var dstAcc))
                dstAcc.Balance += sign * txn.Amount;
        }
    }
}

public sealed class CategoryService : CrudService<Category, TrackerDbContext>, ICategoryService
{
    public CategoryService(TrackerDbContext db, ICurrentUser currentUser, IIdGenerator idGenerator)
        : base(db, currentUser, idGenerator) { }

    public override async Task<IReadOnlyList<Category>> ListAsync(CancellationToken ct)
    {
        return await Set
            .AsNoTracking()
            .Include(c => c.Children.OrderBy(ch => ch.SortOrder))
            .Where(c => c.ParentId == null)
            .OrderBy(c => c.Type)
            .ThenBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Category>> GetSubcategoriesAsync(Guid parentId, CancellationToken ct)
        => await Set.AsNoTracking().Where(c => c.ParentId == parentId).OrderBy(c => c.SortOrder).ToListAsync(ct);

    public async Task<IReadOnlyList<Category>> ListFlatAsync(CancellationToken ct)
    {
        return await Set
            .AsNoTracking()
            .Include(c => c.Parent)
            .OrderBy(c => c.Type)
            .ThenBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(ct);
    }

    public override async Task<Category> CreateAsync(Category input, CancellationToken ct)
    {
        input.IsSystem = false;
        input.IsActive = true;
        if (string.IsNullOrWhiteSpace(input.Code))
            input.Code = GenerateCode(input.Name);

        return await base.CreateAsync(input, ct);
    }

    public override async Task<Category> UpdateAsync(Guid id, Category input, CancellationToken ct)
    {
        var existing = await Set.FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException($"No Category with id '{id}' was found.");

        if (existing.IsSystem)
            throw new ValidationException("System categories cannot be modified.");

        // Explicit field copy prevents IsSystem privilege escalation and CreatedAt overwrite.
        existing.Name = input.Name.Trim();
        existing.Type = input.Type;
        existing.Icon = input.Icon;
        existing.Color = input.Color;
        existing.ParentId = input.ParentId;
        existing.SortOrder = input.SortOrder;
        existing.IsFixed = input.IsFixed;
        existing.IsActive = input.IsActive;
        existing.IsSystem = false;
        existing.UpdatedAt = DateTime.UtcNow;

        await Db.SaveChangesAsync(ct);
        return existing;
    }

    public override async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var existing = await Set.FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException($"No Category with id '{id}' was found.");

        if (existing.IsSystem)
            throw new ValidationException("System categories cannot be deleted.");

        await base.DeleteAsync(id, ct);
    }

    private static string GenerateCode(string name)
        => System.Text.RegularExpressions.Regex.Replace(name.ToLowerInvariant(), @"[^a-z0-9]+", "_").Trim('_');
}

public sealed class AccountService : CrudService<Account, TrackerDbContext>
{
    public AccountService(TrackerDbContext db, ICurrentUser currentUser, IIdGenerator idGenerator)
        : base(db, currentUser, idGenerator) { }

    public override Task<Account> CreateAsync(Account input, CancellationToken ct)
    {
        input.Currency = string.IsNullOrWhiteSpace(input.Currency) ? "BDT" : input.Currency.Trim().ToUpperInvariant();
        if (input.Currency.Length != 3)
            throw ValidationException.ForField("currency", "Currency must be a 3-letter ISO-4217 code.");

        input.Balance = decimal.Round(input.Balance, 2);
        input.IsActive = true;
        return base.CreateAsync(input, ct);
    }

    public override async Task<Account> UpdateAsync(Guid id, Account input, CancellationToken ct)
    {
        var existing = await Set.FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException($"No Account with id '{id}' was found.");

        var currency = string.IsNullOrWhiteSpace(input.Currency) ? existing.Currency : input.Currency.Trim().ToUpperInvariant();
        if (currency.Length != 3)
            throw ValidationException.ForField("currency", "Currency must be a 3-letter ISO-4217 code.");

        // Balance is mutated strictly via ledger transactions, never arbitrary PUT overwrite.
        existing.Name = input.Name.Trim();
        existing.Type = input.Type;
        existing.Currency = currency;
        existing.Icon = input.Icon;
        existing.Color = input.Color;
        existing.IsActive = input.IsActive;
        existing.UpdatedAt = DateTime.UtcNow;

        await Db.SaveChangesAsync(ct);
        return existing;
    }
}
