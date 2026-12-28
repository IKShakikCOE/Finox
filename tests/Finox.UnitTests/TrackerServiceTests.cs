using Finox.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using Tracker.Application.DTOs.Accounts;
using Tracker.Application.DTOs.Budgets;
using Tracker.Application.DTOs.Transactions;
using Tracker.Domain;
using Tracker.Infrastructure.Persistence;
using Tracker.Infrastructure.Services;
using Xunit;

namespace Finox.UnitTests;

public sealed class TrackerServiceTests
{
    private static TrackerDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TrackerDbContext>()
            .UseNpgsql("Host=localhost;Database=unused;Username=u;Password=p")
            .UseSnakeCaseNamingConvention()
            .Options;

        return new TrackerDbContext(options, new StubUser());
    }

    [Fact]
    public async Task AccountService_Create_RejectsInvalidCurrency()
    {
        await using var db = CreateContext();
        var service = new AccountService(db, new StubUser(), new GuidIdGenerator());

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(new CreateAccountRequest
            {
                Name = "Wallet",
                Type = AccountType.CASH,
                Balance = 100m,
                Currency = "US"
            }, CancellationToken.None));
    }

    [Fact]
    public async Task TransactionService_Create_RejectsNonPositiveAmount()
    {
        await using var db = CreateContext();
        var service = new TransactionService(db, new StubUser(), new GuidIdGenerator());

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(new SaveTransactionRequest
            {
                Title = "Bad Tx",
                Amount = 0m,
                Type = FlowType.EXPENSE,
                Date = new DateOnly(2026, 12, 28)
            }, CancellationToken.None));
    }

    [Fact]
    public async Task TransactionService_Create_RejectsSameAccountTransfer()
    {
        await using var db = CreateContext();
        var service = new TransactionService(db, new StubUser(), new GuidIdGenerator());
        var accId = Guid.CreateVersion7();

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(new SaveTransactionRequest
            {
                Title = "Self Transfer",
                Amount = 500m,
                Type = FlowType.TRANSFER,
                Date = new DateOnly(2026, 12, 28),
                AccountId = accId,
                ToAccountId = accId
            }, CancellationToken.None));
    }

    [Fact]
    public async Task TransactionService_Create_RejectsTransferWithoutDestination()
    {
        await using var db = CreateContext();
        var service = new TransactionService(db, new StubUser(), new GuidIdGenerator());

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(new SaveTransactionRequest
            {
                Title = "Incomplete Transfer",
                Amount = 500m,
                Type = FlowType.TRANSFER,
                Date = new DateOnly(2026, 12, 28),
                AccountId = Guid.CreateVersion7()
            }, CancellationToken.None));
    }

    [Fact]
    public async Task BudgetService_Create_RejectsInvertedDateRange()
    {
        await using var db = CreateContext();
        var service = new BudgetService(db, new StubUser(), new GuidIdGenerator());

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(new SaveBudgetRequest
            {
                CategoryId = Guid.CreateVersion7(),
                AllocatedAmount = 10000m,
                Period = BudgetPeriod.CUSTOM,
                StartDate = new DateOnly(2026, 12, 31),
                EndDate = new DateOnly(2026, 12, 1)
            }, CancellationToken.None));
    }

    [Fact]
    public async Task BudgetService_Create_RejectsOutOfRangeThreshold()
    {
        await using var db = CreateContext();
        var service = new BudgetService(db, new StubUser(), new GuidIdGenerator());

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(new SaveBudgetRequest
            {
                CategoryId = Guid.CreateVersion7(),
                AllocatedAmount = 10000m,
                Period = BudgetPeriod.MONTHLY,
                AlertThreshold = 150
            }, CancellationToken.None));
    }

    private sealed class StubUser : ICurrentUser
    {
        public bool IsAuthenticated => true;
        public Guid Id => Guid.Parse("22222222-2222-2222-2222-222222222222");
        public string Username => "tracker-tester";
        public string? Email => "tracker@finox.local";
        public string? FullName => "Tracker Tester";
    }
}
