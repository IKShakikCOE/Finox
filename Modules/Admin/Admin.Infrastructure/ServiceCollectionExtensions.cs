using Admin.Domain;
using Admin.Infrastructure.Persistence;
using Admin.Infrastructure.Services;
using Finox.Shared.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Admin.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAdminInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddModuleDbContext<AdminDbContext>(configuration);

        services.AddScoped<IAdminService, AdminService>();

        return services;
    }
}
