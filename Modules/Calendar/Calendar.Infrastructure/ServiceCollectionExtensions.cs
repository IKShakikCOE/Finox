using Calendar.Application.Interfaces;
using Calendar.Infrastructure.Persistence;
using Calendar.Infrastructure.Services;
using Finox.Shared.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Calendar.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCalendarInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddModuleDbContext<CalendarDbContext>(configuration);
        services.AddScoped<ICalendarEventService, CalendarEventService>();
        return services;
    }
}
