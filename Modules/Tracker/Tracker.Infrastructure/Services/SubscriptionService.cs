using Finox.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using Tracker.Application;
using Tracker.Application.DTOs.Subscriptions;
using Tracker.Domain;
using Tracker.Infrastructure.Persistence;

namespace Tracker.Infrastructure.Services;

public sealed class SubscriptionService : ISubscriptionService
{
    private readonly TrackerDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IIdGenerator _idGen;

    public SubscriptionService(TrackerDbContext db, ICurrentUser currentUser, IIdGenerator idGen)
    {
        _db = db;
        _currentUser = currentUser;
        _idGen = idGen;
    }

    public async Task<IReadOnlyList<SubscriptionDto>> ListAsync(CancellationToken ct)
    {
        var items = await _db.Subscriptions.AsNoTracking()
            .Include(s => s.History.OrderByDescending(h => h.Date))
            .OrderBy(s => s.NextBillingDate)
            .ToListAsync(ct);

        return items.Select(Map).ToList();
    }

    public async Task<SubscriptionDto> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var item = await _db.Subscriptions.AsNoTracking()
            .Include(s => s.History.OrderByDescending(h => h.Date))
            .FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw new NotFoundException($"No Subscription with id '{id}' was found.");

        return Map(item);
    }

    public async Task<SubscriptionDto> CreateAsync(SaveSubscriptionRequest request, CancellationToken ct)
    {
        var (currency, rate, bdt) = await ValidateAsync(request, ct);

        var entity = new Subscription
        {
            Id = _idGen.NewId(),
            OwnerId = _currentUser.Id,
            Name = request.Name.Trim(),
            Provider = request.Provider?.Trim(),
            Plan = request.Plan?.Trim(),
            CategoryId = request.CategoryId,
            AccountId = request.AccountId,
            BillingCycle = request.BillingCycle,
            PriceAmount = MoneyHelper.RoundMoney(request.PriceAmount),
            Currency = currency,
            ExchangeRate = rate,
            BdtEquivalent = bdt,
            StartDate = request.StartDate,
            NextBillingDate = request.NextBillingDate,
            ReminderDays = request.ReminderDays,
            ProviderUrl = request.ProviderUrl?.Trim(),
            Remarks = request.Remarks?.Trim(),
            AutoRenew = request.AutoRenew,
            Status = request.Status,
            IconClass = request.IconClass.Trim(),
            ColorHex = request.ColorHex.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.Subscriptions.Add(entity);
        await _db.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task<SubscriptionDto> UpdateAsync(Guid id, SaveSubscriptionRequest request, CancellationToken ct)
    {
        var (currency, rate, bdt) = await ValidateAsync(request, ct);

        var existing = await _db.Subscriptions
            .Include(s => s.History.OrderByDescending(h => h.Date))
            .FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw new NotFoundException($"No Subscription with id '{id}' was found.");

        existing.Name = request.Name.Trim();
        existing.Provider = request.Provider?.Trim();
        existing.Plan = request.Plan?.Trim();
        existing.CategoryId = request.CategoryId;
        existing.AccountId = request.AccountId;
        existing.BillingCycle = request.BillingCycle;
        existing.PriceAmount = MoneyHelper.RoundMoney(request.PriceAmount);
        existing.Currency = currency;
        existing.ExchangeRate = rate;
        existing.BdtEquivalent = bdt;
        existing.StartDate = request.StartDate;
        existing.NextBillingDate = request.NextBillingDate;
        existing.ReminderDays = request.ReminderDays;
        existing.ProviderUrl = request.ProviderUrl?.Trim();
        existing.Remarks = request.Remarks?.Trim();
        existing.AutoRenew = request.AutoRenew;
        existing.Status = request.Status;
        existing.IconClass = request.IconClass.Trim();
        existing.ColorHex = request.ColorHex.Trim();
        existing.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Map(existing);
    }

    public async Task<SubscriptionDto> RecordPaymentAsync(Guid subscriptionId, RecordSubscriptionPaymentRequest request, CancellationToken ct)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var sub = await _db.Subscriptions.FirstOrDefaultAsync(s => s.Id == subscriptionId, ct)
            ?? throw new NotFoundException($"No Subscription with id '{subscriptionId}' was found.");

        if (request.Amount <= 0)
            throw ValidationException.ForField("amount", "Payment amount must be greater than zero.");

        var (currency, rate, bdt) = MoneyHelper.ComputeBdtSnapshot(
            request.Amount, request.Currency ?? sub.Currency, request.ExchangeRate <= 0 ? sub.ExchangeRate : request.ExchangeRate);

        if (request.AccountId.HasValue && !await _db.Accounts.AnyAsync(a => a.Id == request.AccountId.Value, ct))
            throw ValidationException.ForField("accountId", "Account was not found.");

        if (request.TransactionId.HasValue && !await _db.Transactions.AnyAsync(t => t.Id == request.TransactionId.Value, ct))
            throw ValidationException.ForField("transactionId", "Transaction was not found.");

        var paymentDate = request.Date ?? DateOnly.FromDateTime(DateTime.UtcNow);
        _db.SubscriptionPaymentHistories.Add(new SubscriptionPaymentHistory
        {
            Id = _idGen.NewId(),
            OwnerId = _currentUser.Id,
            SubscriptionId = sub.Id,
            Date = paymentDate,
            Amount = MoneyHelper.RoundMoney(request.Amount),
            Currency = currency,
            ExchangeRate = rate,
            BdtEquivalent = bdt,
            AccountId = request.AccountId,
            TransactionId = request.TransactionId,
            Note = request.Note.Trim(),
            CreatedAt = DateTime.UtcNow
        });

        sub.NextBillingDate = sub.BillingCycle switch
        {
            BillingCycle.WEEKLY => sub.NextBillingDate.AddDays(7),
            BillingCycle.YEARLY => sub.NextBillingDate.AddYears(1),
            _ => sub.NextBillingDate.AddMonths(1)
        };
        sub.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return await GetByIdAsync(subscriptionId, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var existing = await _db.Subscriptions.FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw new NotFoundException($"No Subscription with id '{id}' was found.");

        existing.DeletedAt = DateTime.UtcNow;
        existing.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    private async Task<(string Currency, decimal Rate, decimal Bdt)> ValidateAsync(SaveSubscriptionRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw ValidationException.ForField("name", "Subscription name is required.");
        if (request.PriceAmount <= 0)
            throw ValidationException.ForField("priceAmount", "Price must be greater than zero.");
        if (request.CategoryId.HasValue && !await _db.Categories.AnyAsync(c => c.Id == request.CategoryId.Value, ct))
            throw ValidationException.ForField("categoryId", "Category was not found.");
        if (request.AccountId.HasValue && !await _db.Accounts.AnyAsync(a => a.Id == request.AccountId.Value, ct))
            throw ValidationException.ForField("accountId", "Account was not found.");

        return MoneyHelper.ComputeBdtSnapshot(request.PriceAmount, request.Currency, request.ExchangeRate);
    }

    private static SubscriptionDto Map(Subscription s)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var daysRemaining = s.NextBillingDate.DayNumber - today.DayNumber;
        var history = s.History
            .OrderByDescending(h => h.Date)
            .Select(h => new SubscriptionPaymentDto(
                h.Id, h.SubscriptionId, h.Date, h.Amount, h.Currency,
                h.ExchangeRate, h.BdtEquivalent, h.AccountId, h.TransactionId, h.Note, h.CreatedAt))
            .ToList();

        return new SubscriptionDto(
            s.Id, s.Name, s.Provider, s.Plan, s.CategoryId, s.AccountId,
            s.BillingCycle, s.PriceAmount, s.Currency, s.ExchangeRate, s.BdtEquivalent,
            s.StartDate, s.NextBillingDate, daysRemaining, s.ReminderDays, s.ProviderUrl,
            s.Remarks, s.AutoRenew, s.Status, s.IconClass, s.ColorHex, history,
            s.CreatedAt, s.UpdatedAt);
    }
}
