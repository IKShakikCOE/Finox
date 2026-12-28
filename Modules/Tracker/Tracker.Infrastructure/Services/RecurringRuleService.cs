using Finox.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using Tracker.Application;
using Tracker.Application.DTOs.Recurring;
using Tracker.Domain;
using Tracker.Infrastructure.Persistence;

namespace Tracker.Infrastructure.Services;

public sealed class RecurringRuleService : IRecurringRuleService
{
    private readonly TrackerDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IIdGenerator _idGen;

    public RecurringRuleService(TrackerDbContext db, ICurrentUser currentUser, IIdGenerator idGen)
    {
        _db = db;
        _currentUser = currentUser;
        _idGen = idGen;
    }

    public async Task<IReadOnlyList<RecurringRuleDto>> ListAsync(CancellationToken ct)
        => await _db.RecurringRules.AsNoTracking()
            .OrderBy(r => r.NextExecutionDate)
            .Select(r => new RecurringRuleDto(
                r.Id, r.Title, r.Type, r.Frequency, r.Amount, r.AccountId, r.CategoryId,
                r.NextExecutionDate, r.AutoPost, r.IsActive, r.CreatedAt, r.UpdatedAt))
            .ToListAsync(ct);

    public async Task<RecurringRuleDto> GetByIdAsync(Guid id, CancellationToken ct)
        => await _db.RecurringRules.AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RecurringRuleDto(
                r.Id, r.Title, r.Type, r.Frequency, r.Amount, r.AccountId, r.CategoryId,
                r.NextExecutionDate, r.AutoPost, r.IsActive, r.CreatedAt, r.UpdatedAt))
            .FirstOrDefaultAsync(ct)
           ?? throw new NotFoundException($"No RecurringRule with id '{id}' was found.");

    public async Task<RecurringRuleDto> CreateAsync(SaveRecurringRuleRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);

        var entity = new RecurringRule
        {
            Id = _idGen.NewId(),
            OwnerId = _currentUser.Id,
            Title = request.Title.Trim(),
            Type = request.Type,
            Frequency = request.Frequency,
            Amount = MoneyHelper.RoundMoney(request.Amount),
            AccountId = request.AccountId,
            CategoryId = request.CategoryId,
            NextExecutionDate = request.NextExecutionDate,
            AutoPost = request.AutoPost,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _db.RecurringRules.Add(entity);
        await _db.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task<RecurringRuleDto> UpdateAsync(Guid id, SaveRecurringRuleRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);

        var existing = await _db.RecurringRules.FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException($"No RecurringRule with id '{id}' was found.");

        existing.Title = request.Title.Trim();
        existing.Type = request.Type;
        existing.Frequency = request.Frequency;
        existing.Amount = MoneyHelper.RoundMoney(request.Amount);
        existing.AccountId = request.AccountId;
        existing.CategoryId = request.CategoryId;
        existing.NextExecutionDate = request.NextExecutionDate;
        existing.AutoPost = request.AutoPost;
        existing.IsActive = request.IsActive;
        existing.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Map(existing);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var existing = await _db.RecurringRules.FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException($"No RecurringRule with id '{id}' was found.");

        _db.RecurringRules.Remove(existing);
        await _db.SaveChangesAsync(ct);
    }

    private async Task ValidateAsync(SaveRecurringRuleRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
            throw ValidationException.ForField("title", "Title is required.");
        if (request.Amount <= 0)
            throw ValidationException.ForField("amount", "Amount must be greater than zero.");
        if (request.AccountId.HasValue && !await _db.Accounts.AnyAsync(a => a.Id == request.AccountId.Value, ct))
            throw ValidationException.ForField("accountId", "Account was not found.");
        if (request.CategoryId.HasValue && !await _db.Categories.AnyAsync(c => c.Id == request.CategoryId.Value, ct))
            throw ValidationException.ForField("categoryId", "Category was not found.");
    }

    private static RecurringRuleDto Map(RecurringRule r) => new(
        r.Id, r.Title, r.Type, r.Frequency, r.Amount, r.AccountId, r.CategoryId,
        r.NextExecutionDate, r.AutoPost, r.IsActive, r.CreatedAt, r.UpdatedAt);
}
