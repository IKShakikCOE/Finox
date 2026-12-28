using Finox.Shared.Infrastructure;
using Income.Application.Interfaces;
using Income.Infrastructure.Persistence;
using Income.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Income.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddIncomeInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddModuleDbContext<IncomeDbContext>(configuration);
        services.AddScoped<IIncomeRecordService, IncomeRecordService>();
        services.AddScoped<IEmploymentHistoryService, EmploymentHistoryService>();
        services.AddScoped<ISalaryBreakdownService, SalaryBreakdownService>();
        return services;
    }
}
