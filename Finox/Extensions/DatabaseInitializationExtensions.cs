namespace Finox.Extensions;

/// <summary>
/// Idempotent development/staging seed runner. Schema DDL is strictly managed by
/// versioned migrations — never silent startup GenerateCreateScript() loops.
/// </summary>
public static class DatabaseInitializationExtensions
{
    public static async Task SeedDevelopmentDataAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseSeeder");

        try
        {
            var bankDb = sp.GetRequiredService<Bank.Infrastructure.Persistence.BankDbContext>();
            await Bank.Infrastructure.Persistence.BankSeeder.SeedAsync(bankDb);

            var insuranceDb = sp.GetRequiredService<Insurance.Infrastructure.Persistence.InsuranceDbContext>();
            await Insurance.Infrastructure.Persistence.InsuranceSeeder.SeedAsync(insuranceDb);

            var mutualFundsDb = sp.GetRequiredService<MutualFunds.Infrastructure.Persistence.MutualFundsDbContext>();
            await MutualFunds.Infrastructure.Persistence.MutualFundsSeeder.SeedAsync(mutualFundsDb);

            var newsDb = sp.GetRequiredService<News.Infrastructure.Persistence.NewsDbContext>();
            await News.Infrastructure.Persistence.NewsSeeder.SeedAsync(newsDb);

            var trackerDb = sp.GetRequiredService<Tracker.Infrastructure.Persistence.TrackerDbContext>();
            await Tracker.Infrastructure.Persistence.TrackerSeeder.SeedAsync(trackerDb);

            var investmentDb = sp.GetRequiredService<Investment.Infrastructure.Persistence.InvestmentDbContext>();
            await Investment.Infrastructure.Persistence.InvestmentSeeder.SeedAsync(investmentDb);

            var calendarDb = sp.GetRequiredService<Calendar.Infrastructure.Persistence.CalendarDbContext>();
            await Calendar.Infrastructure.Persistence.CalendarSeeder.SeedAsync(calendarDb);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Development seed check failed.");
        }
    }
}
