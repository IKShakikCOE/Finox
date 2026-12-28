using Income.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Income.API;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddIncomeModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddIncomeInfrastructure(configuration);
        return services;
    }
}
