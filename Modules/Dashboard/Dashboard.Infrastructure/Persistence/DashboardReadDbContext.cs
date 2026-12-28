using Dashboard.Domain.ReadModels;
using Finox.Shared.Domain;
using Microsoft.EntityFrameworkCore;

namespace Dashboard.Infrastructure.Persistence;

/// <summary>
/// Dedicated read-only EF Core context for Dashboard reporting queries.
/// Enforces <see cref="QueryTrackingBehavior.NoTracking"/>, blocks writes, and isolates
/// user-owned projections without importing any other module's Infrastructure assembly.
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

    public DbSet<AccountReadModel> Accounts => Set<AccountReadModel>();
    public DbSet<CategoryReadModel> Categories => Set<CategoryReadModel>();
    public DbSet<LedgerTransactionReadModel> Transactions => Set<LedgerTransactionReadModel>();
    public DbSet<BudgetReadModel> Budgets => Set<BudgetReadModel>();
    public DbSet<ArticleReadModel> Articles => Set<ArticleReadModel>();
    public DbSet<AdPlatformReadModel> AdPlatforms => Set<AdPlatformReadModel>();
    public DbSet<AdCampaignReadModel> AdCampaigns => Set<AdCampaignReadModel>();
    public DbSet<MutualFundReadModel> MutualFunds => Set<MutualFundReadModel>();
    public DbSet<BankProductReadModel> BankProducts => Set<BankProductReadModel>();
    public DbSet<CalendarEventReadModel> CalendarEvents => Set<CalendarEventReadModel>();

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

        modelBuilder.Entity<AccountReadModel>(e =>
        {
            e.ToTable("financial_accounts", "tracker");
            e.HasKey(x => x.Id);
            e.HasQueryFilter(x => CurrentOwnerId != null && x.OwnerId == CurrentOwnerId.Value);
        });

        modelBuilder.Entity<CategoryReadModel>(e =>
        {
            e.ToTable("categories", "tracker");
            e.HasKey(x => x.Id);
            e.HasQueryFilter(x => x.OwnerId == null || (CurrentOwnerId != null && x.OwnerId == CurrentOwnerId.Value));
        });

        modelBuilder.Entity<LedgerTransactionReadModel>(e =>
        {
            e.ToTable("ledger_transactions", "tracker");
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
            e.HasQueryFilter(x => CurrentOwnerId != null && x.OwnerId == CurrentOwnerId.Value && x.DeletedAt == null);
        });

        modelBuilder.Entity<BudgetReadModel>(e =>
        {
            e.ToTable("budgets", "tracker");
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
            e.HasQueryFilter(x => CurrentOwnerId != null && x.OwnerId == CurrentOwnerId.Value);
        });

        modelBuilder.Entity<ArticleReadModel>(e =>
        {
            e.ToTable("articles", "news");
            e.HasKey(x => x.Id);
        });

        modelBuilder.Entity<AdPlatformReadModel>(e =>
        {
            e.ToTable("ad_platforms", "investment");
            e.HasKey(x => x.Id);
        });

        modelBuilder.Entity<AdCampaignReadModel>(e =>
        {
            e.ToTable("ad_campaigns", "investment");
            e.HasKey(x => x.Id);
            e.HasQueryFilter(x => CurrentOwnerId != null && x.OwnerId == CurrentOwnerId.Value);
        });

        modelBuilder.Entity<MutualFundReadModel>(e =>
        {
            e.ToTable("funds", "mutual_funds");
            e.HasKey(x => x.Id);
            e.Property(x => x.ReturnRate1Y).HasColumnName("return_rate1y");
        });

        modelBuilder.Entity<BankProductReadModel>(e =>
        {
            e.ToTable("products", "bank");
            e.HasKey(x => x.Id);
        });

        modelBuilder.Entity<CalendarEventReadModel>(e =>
        {
            e.ToTable("events", "calendar");
            e.HasKey(x => x.Id);
            e.HasQueryFilter(x => x.OwnerId == null || (CurrentOwnerId != null && x.OwnerId == CurrentOwnerId.Value));
        });
    }
}
