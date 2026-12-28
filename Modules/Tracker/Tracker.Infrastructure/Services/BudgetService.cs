using Finox.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using Tracker.Application;
using Tracker.Application.DTOs.Budgets;
using Tracker.Domain;
using Tracker.Infrastructure.Persistence;

namespace Tracker.Infrastructure.Services;

public sealed class BudgetService : IBudgetService
{
    private readonly TrackerDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IIdGenerator _idGen;

    public BudgetService(TrackerDbContext db, ICurrentUser currentUser, IIdGenerator idGen)
    {
        _db = db;
        _currentUser = currentUser;
        _idGen = idGen;
    }

    public async Task<IReadOnlyList<BudgetDto>> ListAsync(CancellationToken ct)
        => await Project(_db.Budgets.AsNoTracking().OrderByDescending(b => b.IsActive).ThenBy(b => b.Category!.Name))
            .ToListAsync(ct);

    public async Task<BudgetDto> GetByIdAsync(Guid id, CancellationToken ct)
        => await Project(_db.Budgets.AsNoTracking().Where(b => b.Id == id)).FirstOrDefaultAsync(ct)
           ?? throw new NotFoundException($"No Budget with id '{id}' was found.");

    public async Task<BudgetDto> CreateAsync(SaveBudgetRequest request, CancellationToken ct)
    {
        ValidateRequest(request);
        if (!await _db.Categories.AnyAsync(c => c.Id == request.CategoryId, ct))
            throw ValidationException.ForField("categoryId", "Category was not found.");

        var entity = new Budget
        {
            Id = _idGen.NewId(),
            OwnerId = _currentUser.Id,
            CategoryId = request.CategoryId,
            AllocatedAmount = MoneyHelper.RoundMoney(request.AllocatedAmount),
            Period = request.Period,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            AlertThreshold = request.AlertThreshold,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _db.Budgets.Add(entity);
        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(entity.Id, ct);
    }

    public async Task<BudgetDto> UpdateAsync(Guid id, SaveBudgetRequest request, CancellationToken ct)
    {
        ValidateRequest(request);
        var existing = await _db.Budgets.FirstOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new NotFoundException($"No Budget with id '{id}' was found.");

        if (!await _db.Categories.AnyAsync(c => c.Id == request.CategoryId, ct))
            throw ValidationException.ForField("categoryId", "Category was not found.");

        existing.CategoryId = request.CategoryId;
        existing.AllocatedAmount = MoneyHelper.RoundMoney(request.AllocatedAmount);
        existing.Period = request.Period;
        existing.StartDate = request.StartDate;
        existing.EndDate = request.EndDate;
        existing.AlertThreshold = request.AlertThreshold;
        existing.IsActive = request.IsActive;
        existing.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(existing.Id, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var existing = await _db.Budgets.FirstOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new NotFoundException($"No Budget with id '{id}' was found.");

        _db.Budgets.Remove(existing);
        await _db.SaveChangesAsync(ct);
    }

    private static void ValidateRequest(SaveBudgetRequest request)
    {
        if (request.AllocatedAmount < 0)
            throw ValidationException.ForField("allocatedAmount", "Allocated amount cannot be negative.");
        if (request.StartDate.HasValue && request.EndDate.HasValue && request.EndDate.Value < request.StartDate.Value)
            throw ValidationException.ForField("endDate", "End date cannot be earlier than start date.");
        if (request.AlertThreshold.HasValue && (request.AlertThreshold.Value < 1 || request.AlertThreshold.Value > 100))
            throw ValidationException.ForField("alertThreshold", "Alert threshold must be between 1 and 100.");
    }

    private static IQueryable<BudgetDto> Project(IQueryable<Budget> query)
        => query.Select(b => new BudgetDto(
            b.Id,
            b.CategoryId,
            b.Category != null ? new BudgetCategoryRefDto(b.Category.Id, b.Category.Name, b.Category.Icon, b.Category.Color, b.Category.ParentId) : null,
            b.AllocatedAmount,
            b.Period,
            b.StartDate,
            b.EndDate,
            b.AlertThreshold,
            b.IsActive,
            b.CreatedAt,
            b.UpdatedAt));
}
