using Dashboard.Application.Interfaces;
using Dashboard.Infrastructure.Persistence;
using Dashboard.Infrastructure.Services;
using Finox.Shared.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Dashboard.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDashboardInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddModuleDbContext<DashboardReadDbContext>(configuration);
        services.AddScoped<IDashboardService, DashboardService>();
        return services;
    }
}
