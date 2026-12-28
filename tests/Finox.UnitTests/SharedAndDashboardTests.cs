using Dashboard.Infrastructure.Persistence;
using Finox.Shared.Domain;
using Finox.Shared.Infrastructure.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Finox.UnitTests;

public sealed class SharedAndDashboardTests
{
    [Fact]
    public void GuidIdGenerator_EmitsVersion7Uuid()
    {
        var id = new GuidIdGenerator().NewId();
        Assert.NotEqual(Guid.Empty, id);
        Assert.Equal(7, id.Version);
    }

    [Theory]
    [InlineData(null, "BDT")]
    [InlineData("", "BDT")]
    [InlineData("usd", "USD")]
    [InlineData(" eur ", "EUR")]
    public void MoneyHelper_NormalizeCurrency_ValidCases(string? input, string expected)
    {
        Assert.Equal(expected, MoneyHelper.NormalizeCurrency(input));
    }

    [Theory]
    [InlineData("BD")]
    [InlineData("123")]
    [InlineData("USDT")]
    public void MoneyHelper_NormalizeCurrency_RejectsInvalidCodes(string input)
    {
        Assert.Throws<ValidationException>(() => MoneyHelper.NormalizeCurrency(input));
    }

    [Fact]
    public void MoneyHelper_ComputeBdtSnapshot_HandlesBaseAndForeignCurrency()
    {
        var bdt = MoneyHelper.ComputeBdtSnapshot(1500.456m, "bdt", 999m);
        Assert.Equal(("BDT", 1m, 1500.46m), bdt);

        var usd = MoneyHelper.ComputeBdtSnapshot(100m, "usd", 122.50m);
        Assert.Equal(("USD", 122.50m, 12250.00m), usd);

        Assert.Throws<ValidationException>(() => MoneyHelper.ComputeBdtSnapshot(100m, "USD", 0m));
    }

    [Fact]
    public void MoneyHelper_SafePercentages_HandleZeroTotal()
    {
        Assert.Equal(0, MoneyHelper.SafePercentageInt(50m, 0m));
        Assert.Equal(0d, MoneyHelper.SafePercentageDouble(50m, 0m));
        Assert.Equal(25, MoneyHelper.SafePercentageInt(25m, 100m));
    }

    [Fact]
    public async Task DashboardReadDbContext_IsStrictlyReadOnlyAndNoTracking()
    {
        var options = new DbContextOptionsBuilder<DashboardReadDbContext>()
            .UseNpgsql("Host=localhost;Database=unused;Username=u;Password=p")
            .Options;

        await using var ctx = new DashboardReadDbContext(options, new StubUser());
        Assert.Equal(QueryTrackingBehavior.NoTracking, ctx.ChangeTracker.QueryTrackingBehavior);
        Assert.Throws<InvalidOperationException>(() => ctx.SaveChanges());
        await Assert.ThrowsAsync<InvalidOperationException>(() => ctx.SaveChangesAsync());
    }

    [Fact]
    public void FinoxCoreOptions_FailsFastOnInvalidKeycloakUrl()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Keycloak:BaseUrl"] = "not-a-valid-url",
                ["Keycloak:Realm"] = "finox",
                ["Keycloak:ClientId"] = "finox-app"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddFinoxCoreOptions(config);
        using var sp = services.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() =>
            sp.GetRequiredService<IOptions<KeycloakSettingsOptions>>().Value);
    }

    private sealed class StubUser : ICurrentUser
    {
        public bool IsAuthenticated => true;
        public Guid Id => Guid.Parse("11111111-1111-1111-1111-111111111111");
        public string Username => "tester";
        public string? Email => "tester@finox.local";
        public string? FullName => "Finox Tester";
    }
}
