using Finox.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using Tracker.Application;
using Tracker.Application.DTOs.Goals;
using Tracker.Domain;
using Tracker.Infrastructure.Persistence;

namespace Tracker.Infrastructure.Services;

public sealed class GoalService : IGoalService
{
    private readonly TrackerDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IIdGenerator _idGen;

    public GoalService(TrackerDbContext db, ICurrentUser currentUser, IIdGenerator idGen)
    {
        _db = db;
        _currentUser = currentUser;
        _idGen = idGen;
    }

    public async Task<IReadOnlyList<GoalDto>> ListAsync(CancellationToken ct)
    {
        var goals = await _db.Goals.AsNoTracking()
            .Include(g => g.History.OrderByDescending(h => h.Date))
            .OrderBy(g => g.TargetDate)
            .ToListAsync(ct);

        return goals.Select(Map).ToList();
    }

    public async Task<GoalDto> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var goal = await _db.Goals.AsNoTracking()
            .Include(g => g.History.OrderByDescending(h => h.Date))
            .FirstOrDefaultAsync(g => g.Id == id, ct)
            ?? throw new NotFoundException($"No Goal with id '{id}' was found.");

        return Map(goal);
    }

    public async Task<GoalDto> CreateAsync(SaveGoalRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);

        var entity = new Goal
        {
            Id = _idGen.NewId(),
            OwnerId = _currentUser.Id,
            Name = request.Name.Trim(),
            CategoryId = request.CategoryId,
            TargetAmount = MoneyHelper.RoundMoney(request.TargetAmount),
            CurrentSavedAmount = MoneyHelper.RoundMoney(request.CurrentSavedAmount),
            StartDate = request.StartDate,
            TargetDate = request.TargetDate,
            Status = request.CurrentSavedAmount >= request.TargetAmount ? GoalStatus.COMPLETED : request.Status,
            IconClass = request.IconClass.Trim(),
            ColorHex = request.ColorHex.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.Goals.Add(entity);
        await _db.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task<GoalDto> UpdateAsync(Guid id, SaveGoalRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);

        var existing = await _db.Goals
            .Include(g => g.History.OrderByDescending(h => h.Date))
            .FirstOrDefaultAsync(g => g.Id == id, ct)
            ?? throw new NotFoundException($"No Goal with id '{id}' was found.");

        existing.Name = request.Name.Trim();
        existing.CategoryId = request.CategoryId;
        existing.TargetAmount = MoneyHelper.RoundMoney(request.TargetAmount);
        existing.CurrentSavedAmount = MoneyHelper.RoundMoney(request.CurrentSavedAmount);
        existing.StartDate = request.StartDate;
        existing.TargetDate = request.TargetDate;
        existing.Status = existing.CurrentSavedAmount >= existing.TargetAmount ? GoalStatus.COMPLETED : request.Status;
        existing.IconClass = request.IconClass.Trim();
        existing.ColorHex = request.ColorHex.Trim();
        existing.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Map(existing);
    }

    public async Task<GoalDto> RecordContributionAsync(Guid goalId, RecordGoalContributionRequest request, CancellationToken ct)
    {
        var amount = MoneyHelper.RoundMoney(request.Amount);
        if (amount <= 0)
            throw ValidationException.ForField("amount", "Contribution amount must be greater than zero.");

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var goal = await _db.Goals
            .Include(g => g.History.OrderByDescending(h => h.Date))
            .FirstOrDefaultAsync(g => g.Id == goalId, ct)
            ?? throw new NotFoundException($"No Goal with id '{goalId}' was found.");

        if (request.AccountId.HasValue && !await _db.Accounts.AnyAsync(a => a.Id == request.AccountId.Value, ct))
            throw ValidationException.ForField("accountId", "Account was not found.");

        if (request.TransactionId.HasValue && !await _db.Transactions.AnyAsync(t => t.Id == request.TransactionId.Value, ct))
            throw ValidationException.ForField("transactionId", "Transaction was not found.");

        var nextBalance = request.Type == GoalContributionType.DEPOSIT
            ? goal.CurrentSavedAmount + amount
            : goal.CurrentSavedAmount - amount;

        if (nextBalance < 0)
            throw ValidationException.ForField("amount", "Withdrawal cannot exceed current saved amount.");

        goal.CurrentSavedAmount = MoneyHelper.RoundMoney(nextBalance);
        if (goal.CurrentSavedAmount >= goal.TargetAmount)
            goal.Status = GoalStatus.COMPLETED;
        else if (goal.Status == GoalStatus.COMPLETED)
            goal.Status = GoalStatus.IN_PROGRESS;
        goal.UpdatedAt = DateTime.UtcNow;

        _db.GoalTransactions.Add(new GoalTransaction
        {
            Id = _idGen.NewId(),
            OwnerId = _currentUser.Id,
            GoalId = goal.Id,
            Type = request.Type,
            Amount = amount,
            AccountId = request.AccountId,
            TransactionId = request.TransactionId,
            Date = request.Date ?? DateOnly.FromDateTime(DateTime.UtcNow),
            Note = request.Note.Trim(),
            BalanceAfter = goal.CurrentSavedAmount,
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return await GetByIdAsync(goalId, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var existing = await _db.Goals.FirstOrDefaultAsync(g => g.Id == id, ct)
            ?? throw new NotFoundException($"No Goal with id '{id}' was found.");

        existing.DeletedAt = DateTime.UtcNow;
        existing.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    private async Task ValidateAsync(SaveGoalRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw ValidationException.ForField("name", "Goal name is required.");
        if (request.TargetAmount <= 0)
            throw ValidationException.ForField("targetAmount", "Target amount must be greater than zero.");
        if (request.TargetDate < request.StartDate)
            throw ValidationException.ForField("targetDate", "Target date cannot be earlier than start date.");
        if (request.CategoryId.HasValue && !await _db.Categories.AnyAsync(c => c.Id == request.CategoryId.Value, ct))
            throw ValidationException.ForField("categoryId", "Category was not found.");
    }

    private static GoalDto Map(Goal g)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var monthsRemaining = Math.Max(0, ((g.TargetDate.Year - today.Year) * 12) + g.TargetDate.Month - today.Month);
        var remaining = Math.Max(0m, g.TargetAmount - g.CurrentSavedAmount);
        var monthlyDeposit = monthsRemaining > 0 ? MoneyHelper.RoundMoney(remaining / monthsRemaining) : remaining;
        var pct = g.TargetAmount > 0 ? Math.Min(100m, MoneyHelper.RoundMoney(g.CurrentSavedAmount * 100m / g.TargetAmount)) : 0m;

        var history = g.History
            .OrderByDescending(h => h.Date)
            .Select(h => new GoalContributionDto(
                h.Id, h.GoalId, h.Type, h.Amount, h.AccountId,
                h.TransactionId, h.Date, h.Note, h.BalanceAfter, h.CreatedAt))
            .ToList();

        return new GoalDto(
            g.Id, g.Name, g.CategoryId, g.TargetAmount, g.CurrentSavedAmount,
            g.StartDate, g.TargetDate, monthsRemaining, monthlyDeposit, pct,
            g.Status, g.IconClass, g.ColorHex, history, g.CreatedAt, g.UpdatedAt);
    }
}
