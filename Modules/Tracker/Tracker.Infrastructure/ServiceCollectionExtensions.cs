using Finox.Shared.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Tracker.Application;
using Tracker.Application.Interfaces;
using Tracker.Infrastructure.Persistence;
using Tracker.Infrastructure.Services;

namespace Tracker.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTrackerInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddModuleDbContext<TrackerDbContext>(configuration);

        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<ITransactionService, TransactionService>();
        services.AddScoped<IBudgetService, BudgetService>();
        services.AddScoped<IGoalService, GoalService>();
        services.AddScoped<ISubscriptionService, SubscriptionService>();
        services.AddScoped<IRecurringRuleService, RecurringRuleService>();
        services.AddScoped<IDebtService, DebtService>();
        services.AddScoped<IFinancialNoteService, FinancialNoteService>();

        return services;
    }
}
