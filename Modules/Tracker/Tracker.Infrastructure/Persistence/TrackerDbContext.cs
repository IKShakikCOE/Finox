using System.Linq.Expressions;
using Finox.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using Tracker.Domain;

namespace Tracker.Infrastructure.Persistence;

/// <summary>
/// Tracker module EF Core context mapped to PostgreSQL schema <c>tracker</c>.
/// Enforces strict per-user isolation, soft-delete filtering, text-enum conversion,
/// decimal precision, and optimistic concurrency tokens (<c>xmin</c>).
/// </summary>
public class TrackerDbContext : DbContext
{
    private readonly ICurrentUser _currentUser;

    public TrackerDbContext(DbContextOptions<TrackerDbContext> options, ICurrentUser currentUser)
        : base(options)
    {
        _currentUser = currentUser;
    }

    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<Goal> Goals => Set<Goal>();
    public DbSet<GoalTransaction> GoalTransactions => Set<GoalTransaction>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<SubscriptionPaymentHistory> SubscriptionPaymentHistories => Set<SubscriptionPaymentHistory>();
    public DbSet<RecurringRule> RecurringRules => Set<RecurringRule>();
    public DbSet<Debt> Debts => Set<Debt>();
    public DbSet<DebtRepayment> DebtRepayments => Set<DebtRepayment>();
    public DbSet<FinancialNote> FinancialNotes => Set<FinancialNote>();

    public Guid? CurrentOwnerId => _currentUser.IsAuthenticated ? _currentUser.Id : null;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("tracker");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TrackerDbContext).Assembly);

        modelBuilder.Entity<Account>(e =>
        {
            e.ToTable("financial_accounts");
            e.HasKey(x => x.Id);
            e.Property(x => x.OwnerId).IsRequired();
            e.Property(x => x.Type).HasConversion<string>().IsRequired();
            e.Property(x => x.Balance).HasPrecision(18, 2);
            e.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            e.Property<uint>("xmin").IsRowVersion();
            e.HasQueryFilter(x => x.OwnerId != null && x.OwnerId == CurrentOwnerId);
        });

        modelBuilder.Entity<Category>(e =>
        {
            e.ToTable("categories");
            e.HasKey(x => x.Id);
            e.Property(x => x.Type).HasConversion<string>().IsRequired();
            e.HasQueryFilter(x => x.OwnerId == null || (x.OwnerId != null && x.OwnerId == CurrentOwnerId));
        });

        modelBuilder.Entity<Transaction>(e =>
        {
            e.ToTable("ledger_transactions");
            e.HasKey(x => x.Id);
            e.Property(x => x.OwnerId).IsRequired();
            e.Property(x => x.Type).HasConversion<string>().IsRequired();
            e.Property(x => x.PaymentMethod).HasConversion<string>();
            e.Property(x => x.RecurringFrequency).HasConversion<string>();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.ExchangeRate).HasPrecision(18, 6);
            e.Property(x => x.BdtEquivalent).HasPrecision(18, 2);
            e.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            e.HasOne(x => x.Account).WithMany(a => a.Transactions).HasForeignKey(x => x.AccountId);
            e.HasOne(x => x.Category).WithMany(c => c.Transactions).HasForeignKey(x => x.CategoryId);
            e.HasQueryFilter(x => x.OwnerId != null && x.OwnerId == CurrentOwnerId && x.DeletedAt == null);
        });

        modelBuilder.Entity<Budget>(e =>
        {
            e.ToTable("budgets");
            e.HasKey(x => x.Id);
            e.Property(x => x.OwnerId).IsRequired();
            e.Property(x => x.Period).HasConversion<string>().IsRequired();
            e.Property(x => x.AllocatedAmount).HasPrecision(18, 2);
            e.Property<uint>("xmin").IsRowVersion();
            e.HasOne(x => x.Category)
                .WithMany(c => c.Budgets)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.OwnerId != null && x.OwnerId == CurrentOwnerId);
        });

        modelBuilder.Entity<Goal>(e =>
        {
            e.ToTable("goals");
            e.HasKey(x => x.Id);
            e.Property(x => x.OwnerId).IsRequired();
            e.Property(x => x.Status).HasConversion<string>().IsRequired();
            e.Property(x => x.TargetAmount).HasPrecision(18, 2);
            e.Property(x => x.CurrentSavedAmount).HasPrecision(18, 2);
            e.Property<uint>("xmin").IsRowVersion();
            e.HasQueryFilter(x => x.OwnerId != null && x.OwnerId == CurrentOwnerId && x.DeletedAt == null);
        });

        modelBuilder.Entity<GoalTransaction>(e =>
        {
            e.ToTable("goal_contributions");
            e.HasKey(x => x.Id);
            e.Property(x => x.OwnerId).IsRequired();
            e.Property(x => x.Type).HasConversion<string>().IsRequired();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.BalanceAfter).HasPrecision(18, 2);
            e.HasOne(x => x.Goal).WithMany(g => g.History).HasForeignKey(x => x.GoalId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OwnerId != null && x.OwnerId == CurrentOwnerId);
        });

        modelBuilder.Entity<Subscription>(e =>
        {
            e.ToTable("subscriptions");
            e.HasKey(x => x.Id);
            e.Property(x => x.OwnerId).IsRequired();
            e.Property(x => x.BillingCycle).HasConversion<string>().IsRequired();
            e.Property(x => x.Status).HasConversion<string>().IsRequired();
            e.Property(x => x.PriceAmount).HasPrecision(18, 2);
            e.Property(x => x.ExchangeRate).HasPrecision(18, 6);
            e.Property(x => x.BdtEquivalent).HasPrecision(18, 2);
            e.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            e.HasQueryFilter(x => x.OwnerId != null && x.OwnerId == CurrentOwnerId && x.DeletedAt == null);
        });

        modelBuilder.Entity<SubscriptionPaymentHistory>(e =>
        {
            e.ToTable("subscription_payments");
            e.HasKey(x => x.Id);
            e.Property(x => x.OwnerId).IsRequired();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.ExchangeRate).HasPrecision(18, 6);
            e.Property(x => x.BdtEquivalent).HasPrecision(18, 2);
            e.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            e.HasOne(x => x.Subscription).WithMany(s => s.History).HasForeignKey(x => x.SubscriptionId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OwnerId != null && x.OwnerId == CurrentOwnerId);
        });

        modelBuilder.Entity<RecurringRule>(e =>
        {
            e.ToTable("recurring_transaction_rules");
            e.HasKey(x => x.Id);
            e.Property(x => x.OwnerId).IsRequired();
            e.Property(x => x.Type).HasConversion<string>().IsRequired();
            e.Property(x => x.Frequency).HasConversion<string>().IsRequired();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OwnerId != null && x.OwnerId == CurrentOwnerId);
        });

        modelBuilder.Entity<DebtRepayment>(e =>
        {
            e.ToTable("debt_repayments");
            e.HasKey(x => x.Id);
            e.Property(x => x.OwnerId).IsRequired();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.HasOne(x => x.Debt).WithMany(d => d.Repayments).HasForeignKey(x => x.DebtId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OwnerId != null && x.OwnerId == CurrentOwnerId);
        });

        // Debt & FinancialNote configurations live in Persistence/Configurations/, apply filters here too
        modelBuilder.Entity<Debt>().HasQueryFilter(x => x.OwnerId != null && x.OwnerId == CurrentOwnerId && x.DeletedAt == null);
        modelBuilder.Entity<FinancialNote>().HasQueryFilter(x => x.OwnerId != null && x.OwnerId == CurrentOwnerId && x.DeletedAt == null);
    }
}
