using Dashboard.Domain.Entities;
using Finox.Shared.Domain;
using Microsoft.EntityFrameworkCore;

namespace Dashboard.Infrastructure.Persistence;

/// <summary>
/// Dedicated read-only EF Core context for Dashboard reporting queries.
/// Enforces <see cref="QueryTrackingBehavior.NoTracking"/>, blocks writes, and isolates
/// user-owned entities without importing any other module's Infrastructure assembly.
/// </summary>
public sealed class DashboardReadDbContext : DbContext
{
    private readonly ICurrentUser _currentUser;

    public DashboardReadDbContext(DbContextOptions<DashboardReadDbContext> options, ICurrentUser currentUser)
        : base(options)
    {
        _currentUser = currentUser;
        ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        ChangeTracker.AutoDetectChangesEnabled = false;
    }

    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<LedgerTransaction> Transactions => Set<LedgerTransaction>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<Article> Articles => Set<Article>();
    public DbSet<AdPlatform> AdPlatforms => Set<AdPlatform>();
    public DbSet<AdCampaign> AdCampaigns => Set<AdCampaign>();
    public DbSet<MutualFund> MutualFunds => Set<MutualFund>();
    public DbSet<BankProduct> BankProducts => Set<BankProduct>();
    public DbSet<CalendarEvent> CalendarEvents => Set<CalendarEvent>();

    public Guid? CurrentOwnerId => _currentUser.IsAuthenticated ? _currentUser.Id : null;

    public override int SaveChanges() =>
        throw new InvalidOperationException("DashboardReadDbContext is strictly read-only.");

    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new InvalidOperationException("DashboardReadDbContext is strictly read-only.");

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("DashboardReadDbContext is strictly read-only.");

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("DashboardReadDbContext is strictly read-only.");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Account>(e =>
        {
            e.ToTable("financial_accounts", "tracker");
            e.HasKey(x => x.Id);
            e.HasQueryFilter(x => CurrentOwnerId != null && x.OwnerId == CurrentOwnerId.Value);
        });

        modelBuilder.Entity<Category>(e =>
        {
            e.ToTable("categories", "tracker");
            e.HasKey(x => x.Id);
            e.HasQueryFilter(x => x.OwnerId == null || (CurrentOwnerId != null && x.OwnerId == CurrentOwnerId.Value));
        });

        modelBuilder.Entity<LedgerTransaction>(e =>
        {
            e.ToTable("ledger_transactions", "tracker");
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
            e.HasQueryFilter(x => CurrentOwnerId != null && x.OwnerId == CurrentOwnerId.Value && x.DeletedAt == null);
        });

        modelBuilder.Entity<Budget>(e =>
        {
            e.ToTable("budgets", "tracker");
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
            e.HasQueryFilter(x => CurrentOwnerId != null && x.OwnerId == CurrentOwnerId.Value);
        });

        modelBuilder.Entity<Article>(e =>
        {
            e.ToTable("articles", "news");
            e.HasKey(x => x.Id);
        });

        modelBuilder.Entity<AdPlatform>(e =>
        {
            e.ToTable("ad_platforms", "investment");
            e.HasKey(x => x.Id);
        });

        modelBuilder.Entity<AdCampaign>(e =>
        {
            e.ToTable("ad_campaigns", "investment");
            e.HasKey(x => x.Id);
            e.HasQueryFilter(x => CurrentOwnerId != null && x.OwnerId == CurrentOwnerId.Value);
        });

        modelBuilder.Entity<MutualFund>(e =>
        {
            e.ToTable("funds", "mutual_funds");
            e.HasKey(x => x.Id);
            e.Property(x => x.ReturnRate1Y).HasColumnName("return_rate1y");
        });

        modelBuilder.Entity<BankProduct>(e =>
        {
            e.ToTable("products", "bank");
            e.HasKey(x => x.Id);
        });

        modelBuilder.Entity<CalendarEvent>(e =>
        {
            e.ToTable("events", "calendar");
            e.HasKey(x => x.Id);
            e.HasQueryFilter(x => x.OwnerId == null || (CurrentOwnerId != null && x.OwnerId == CurrentOwnerId.Value));
        });
    }
}
