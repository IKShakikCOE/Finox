using Finox.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using Tracker.Application;
using Tracker.Application.DTOs.Transactions;
using Tracker.Domain;
using Tracker.Infrastructure.Persistence;

namespace Tracker.Infrastructure.Services;

public sealed class TransactionService : ITransactionService
{
    private readonly TrackerDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IIdGenerator _idGen;

    public TransactionService(TrackerDbContext db, ICurrentUser currentUser, IIdGenerator idGen)
    {
        _db = db;
        _currentUser = currentUser;
        _idGen = idGen;
    }

    public async Task<IReadOnlyList<TransactionDto>> ListAsync(string? type, string? search, CancellationToken ct)
    {
        IQueryable<Transaction> query = _db.Transactions.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(type) && Enum.TryParse<FlowType>(type, true, out var flowType))
            query = query.Where(t => t.Type == flowType);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(t =>
                t.Title.Contains(search) ||
                (t.Remarks != null && t.Remarks.Contains(search)));

        return await Project(query.OrderByDescending(t => t.Date).ThenByDescending(t => t.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<TransactionDto> GetByIdAsync(Guid id, CancellationToken ct)
        => await Project(_db.Transactions.AsNoTracking().Where(t => t.Id == id)).FirstOrDefaultAsync(ct)
           ?? throw new NotFoundException($"No Transaction with id '{id}' was found.");

    public async Task<TransactionDto> CreateAsync(SaveTransactionRequest request, CancellationToken ct)
    {
        var normalized = await ValidateAndNormalizeAsync(request, ct);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var entity = new Transaction
        {
            Id = _idGen.NewId(),
            OwnerId = _currentUser.Id,
            Title = request.Title.Trim(),
            Amount = normalized.Amount,
            Type = request.Type,
            Date = request.Date,
            CategoryId = request.CategoryId,
            AccountId = request.AccountId,
            ToAccountId = normalized.ToAccountId,
            Currency = normalized.Currency,
            ExchangeRate = normalized.ExchangeRate,
            BdtEquivalent = normalized.BdtEquivalent,
            PaymentMethod = request.PaymentMethod,
            Remarks = request.Remarks?.Trim(),
            IsRecurring = request.IsRecurring,
            RecurringFrequency = request.RecurringFrequency,
            RecurringRuleId = request.RecurringRuleId,
            SubscriptionId = request.SubscriptionId,
            GoalId = request.GoalId,
            DebtId = request.DebtId,
            CreatedAt = DateTime.UtcNow
        };

        await ApplyBalanceDeltaAsync(entity, sign: +1, ct);
        _db.Transactions.Add(entity);
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return await GetByIdAsync(entity.Id, ct);
    }

    public async Task<TransactionDto> UpdateAsync(Guid id, SaveTransactionRequest request, CancellationToken ct)
    {
        var normalized = await ValidateAndNormalizeAsync(request, ct);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var existing = await _db.Transactions.FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new NotFoundException($"No Transaction with id '{id}' was found.");

        await ApplyBalanceDeltaAsync(existing, sign: -1, ct);

        existing.Title = request.Title.Trim();
        existing.Amount = normalized.Amount;
        existing.Type = request.Type;
        existing.Date = request.Date;
        existing.CategoryId = request.CategoryId;
        existing.AccountId = request.AccountId;
        existing.ToAccountId = normalized.ToAccountId;
        existing.Currency = normalized.Currency;
        existing.ExchangeRate = normalized.ExchangeRate;
        existing.BdtEquivalent = normalized.BdtEquivalent;
        existing.PaymentMethod = request.PaymentMethod;
        existing.Remarks = request.Remarks?.Trim();
        existing.IsRecurring = request.IsRecurring;
        existing.RecurringFrequency = request.RecurringFrequency;
        existing.RecurringRuleId = request.RecurringRuleId;
        existing.SubscriptionId = request.SubscriptionId;
        existing.GoalId = request.GoalId;
        existing.DebtId = request.DebtId;
        existing.UpdatedAt = DateTime.UtcNow;

        await ApplyBalanceDeltaAsync(existing, sign: +1, ct);
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return await GetByIdAsync(existing.Id, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var existing = await _db.Transactions.FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new NotFoundException($"No Transaction with id '{id}' was found.");

        await ApplyBalanceDeltaAsync(existing, sign: -1, ct);
        existing.DeletedAt = DateTime.UtcNow;
        existing.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task BulkDeleteAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return;

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var txns = await _db.Transactions.Where(t => ids.Contains(t.Id)).ToListAsync(ct);
        var now = DateTime.UtcNow;
        foreach (var txn in txns)
        {
            await ApplyBalanceDeltaAsync(txn, sign: -1, ct);
            txn.DeletedAt = now;
            txn.UpdatedAt = now;
        }

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private async Task<(decimal Amount, string Currency, decimal ExchangeRate, decimal BdtEquivalent, Guid? ToAccountId)>
        ValidateAndNormalizeAsync(SaveTransactionRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
            throw ValidationException.ForField("title", "Title is required.");

        var amount = MoneyHelper.RoundMoney(request.Amount);
        if (amount <= 0)
            throw ValidationException.ForField("amount", "Amount must be greater than zero.");

        var (currency, rate, bdtEquivalent) = MoneyHelper.ComputeBdtSnapshot(
            amount, request.Currency, request.ExchangeRate);

        Guid? toAccountId = null;
        if (request.Type == FlowType.TRANSFER)
        {
            if (!request.AccountId.HasValue || !request.ToAccountId.HasValue)
                throw ValidationException.ForField("toAccountId", "Transfer requires both source and destination accounts.");
            if (request.AccountId.Value == request.ToAccountId.Value)
                throw ValidationException.ForField("toAccountId", "Source and destination accounts cannot be the same.");
            toAccountId = request.ToAccountId;
        }

        if (request.AccountId.HasValue && !await _db.Accounts.AnyAsync(a => a.Id == request.AccountId.Value, ct))
            throw ValidationException.ForField("accountId", "Selected account was not found.");

        if (toAccountId.HasValue && !await _db.Accounts.AnyAsync(a => a.Id == toAccountId.Value, ct))
            throw ValidationException.ForField("toAccountId", "Destination account was not found.");

        if (request.CategoryId.HasValue && !await _db.Categories.AnyAsync(c => c.Id == request.CategoryId.Value, ct))
            throw ValidationException.ForField("categoryId", "Selected category was not found.");

        if (request.RecurringRuleId.HasValue && !await _db.RecurringRules.AnyAsync(r => r.Id == request.RecurringRuleId.Value, ct))
            throw ValidationException.ForField("recurringRuleId", "Recurring rule was not found.");

        if (request.SubscriptionId.HasValue && !await _db.Subscriptions.AnyAsync(s => s.Id == request.SubscriptionId.Value, ct))
            throw ValidationException.ForField("subscriptionId", "Subscription was not found.");

        if (request.GoalId.HasValue && !await _db.Goals.AnyAsync(g => g.Id == request.GoalId.Value, ct))
            throw ValidationException.ForField("goalId", "Goal was not found.");

        if (request.DebtId.HasValue && !await _db.Debts.AnyAsync(d => d.Id == request.DebtId.Value, ct))
            throw ValidationException.ForField("debtId", "Debt was not found.");

        return (amount, currency, rate, bdtEquivalent, toAccountId);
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

        var accounts = await _db.Accounts.Where(a => ids.Contains(a.Id)).ToDictionaryAsync(a => a.Id, ct);

        if (txn.Type == FlowType.INCOME && txn.AccountId.HasValue && accounts.TryGetValue(txn.AccountId.Value, out var incAcc))
            incAcc.Balance += sign * txn.Amount;
        else if (txn.Type == FlowType.EXPENSE && txn.AccountId.HasValue && accounts.TryGetValue(txn.AccountId.Value, out var expAcc))
            expAcc.Balance -= sign * txn.Amount;
        else if (txn.Type == FlowType.TRANSFER)
        {
            if (txn.AccountId.HasValue && accounts.TryGetValue(txn.AccountId.Value, out var srcAcc))
                srcAcc.Balance -= sign * txn.Amount;
            if (txn.ToAccountId.HasValue && accounts.TryGetValue(txn.ToAccountId.Value, out var dstAcc))
                dstAcc.Balance += sign * txn.Amount;
        }
    }

    private static IQueryable<TransactionDto> Project(IQueryable<Transaction> query)
        => query.Select(t => new TransactionDto(
            t.Id,
            t.Title,
            t.Amount,
            t.Type,
            t.Date,
            t.CategoryId,
            t.Category != null ? new TransactionCategoryRefDto(t.Category.Id, t.Category.Name, t.Category.Icon, t.Category.Color) : null,
            t.AccountId,
            t.Account != null ? new TransactionAccountRefDto(t.Account.Id, t.Account.Name, t.Account.Type, t.Account.Currency) : null,
            t.ToAccountId,
            t.Currency,
            t.ExchangeRate,
            t.BdtEquivalent,
            t.PaymentMethod,
            t.Remarks,
            t.IsRecurring,
            t.RecurringFrequency,
            t.RecurringRuleId,
            t.SubscriptionId,
            t.GoalId,
            t.DebtId,
            t.CreatedAt,
            t.UpdatedAt));
}
