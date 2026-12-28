using Finox.Shared.Application;
using Tracker.Application.DTOs.Accounts;
using Tracker.Application.DTOs.Budgets;
using Tracker.Application.DTOs.Categories;
using Tracker.Application.DTOs.Goals;
using Tracker.Application.DTOs.Recurring;
using Tracker.Application.DTOs.Subscriptions;
using Tracker.Application.DTOs.Transactions;

namespace Tracker.Application;

public interface IAccountService
{
    Task<IReadOnlyList<AccountDto>> ListAsync(CancellationToken ct);
    Task<IReadOnlyList<LookupDto>> LookupAsync(CancellationToken ct);
    Task<AccountDto> GetByIdAsync(Guid id, CancellationToken ct);
    Task<AccountDto> CreateAsync(CreateAccountRequest request, CancellationToken ct);
    Task<AccountDto> UpdateAsync(Guid id, UpdateAccountRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
    Task BulkDeleteAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
}

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> ListAsync(CancellationToken ct);
    Task<IReadOnlyList<CategoryDto>> ListFlatAsync(CancellationToken ct);
    Task<IReadOnlyList<CategoryDto>> GetSubcategoriesAsync(Guid parentId, CancellationToken ct);
    Task<CategoryDto> GetByIdAsync(Guid id, CancellationToken ct);
    Task<CategoryDto> CreateAsync(SaveCategoryRequest request, CancellationToken ct);
    Task<CategoryDto> UpdateAsync(Guid id, SaveCategoryRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}

public interface ITransactionService
{
    Task<IReadOnlyList<TransactionDto>> ListAsync(string? type, string? search, CancellationToken ct);
    Task<TransactionDto> GetByIdAsync(Guid id, CancellationToken ct);
    Task<TransactionDto> CreateAsync(SaveTransactionRequest request, CancellationToken ct);
    Task<TransactionDto> UpdateAsync(Guid id, SaveTransactionRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
    Task BulkDeleteAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
}

public interface IBudgetService
{
    Task<IReadOnlyList<BudgetDto>> ListAsync(CancellationToken ct);
    Task<BudgetDto> GetByIdAsync(Guid id, CancellationToken ct);
    Task<BudgetDto> CreateAsync(SaveBudgetRequest request, CancellationToken ct);
    Task<BudgetDto> UpdateAsync(Guid id, SaveBudgetRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}

public interface IGoalService
{
    Task<IReadOnlyList<GoalDto>> ListAsync(CancellationToken ct);
    Task<GoalDto> GetByIdAsync(Guid id, CancellationToken ct);
    Task<GoalDto> CreateAsync(SaveGoalRequest request, CancellationToken ct);
    Task<GoalDto> UpdateAsync(Guid id, SaveGoalRequest request, CancellationToken ct);
    Task<GoalDto> RecordContributionAsync(Guid goalId, RecordGoalContributionRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}

public interface ISubscriptionService
{
    Task<IReadOnlyList<SubscriptionDto>> ListAsync(CancellationToken ct);
    Task<SubscriptionDto> GetByIdAsync(Guid id, CancellationToken ct);
    Task<SubscriptionDto> CreateAsync(SaveSubscriptionRequest request, CancellationToken ct);
    Task<SubscriptionDto> UpdateAsync(Guid id, SaveSubscriptionRequest request, CancellationToken ct);
    Task<SubscriptionDto> RecordPaymentAsync(Guid subscriptionId, RecordSubscriptionPaymentRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}

public interface IRecurringRuleService
{
    Task<IReadOnlyList<RecurringRuleDto>> ListAsync(CancellationToken ct);
    Task<RecurringRuleDto> GetByIdAsync(Guid id, CancellationToken ct);
    Task<RecurringRuleDto> CreateAsync(SaveRecurringRuleRequest request, CancellationToken ct);
    Task<RecurringRuleDto> UpdateAsync(Guid id, SaveRecurringRuleRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}
