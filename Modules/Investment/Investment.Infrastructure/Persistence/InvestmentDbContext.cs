using System.Linq.Expressions;
using Finox.Shared.Domain;
using Investment.Domain;
using Microsoft.EntityFrameworkCore;

namespace Investment.Infrastructure.Persistence;

public class InvestmentDbContext : DbContext
{
    private readonly ICurrentUser _currentUser;

    public InvestmentDbContext(DbContextOptions<InvestmentDbContext> options, ICurrentUser currentUser)
        : base(options)
    {
        _currentUser = currentUser;
    }

    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<Platform> Platforms => Set<Platform>();
    public DbSet<InvestmentLead> InvestmentLeads => Set<InvestmentLead>();
    public DbSet<AuditReport> AuditReports => Set<AuditReport>();
    public DbSet<CrawlJobRecord> CrawlJobRecords => Set<CrawlJobRecord>();

    public Guid? CurrentOwnerId => _currentUser.IsAuthenticated ? _currentUser.Id : null;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("investment");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(InvestmentDbContext).Assembly);

        modelBuilder.Entity<Campaign>(e =>
        {
            e.ToTable("ad_campaigns");
            e.HasKey(x => x.Id);
            e.Property(x => x.Budget).HasPrecision(18, 2);
            e.Property(x => x.Spent).HasPrecision(18, 2);
            e.Property(x => x.Revenue).HasPrecision(18, 2);
        });

        modelBuilder.Entity<Platform>(e =>
        {
            e.ToTable("ad_platforms");
            e.HasKey(x => x.Id);
        });

        modelBuilder.Entity<InvestmentLead>(e =>
        {
            e.ToTable("leads");
            e.HasKey(x => x.Id);
            e.Property(x => x.MinimumInvestment).HasPrecision(18, 2);
            e.Property(x => x.PromisedMonthlyReturnPercent).HasPrecision(6, 3);
            e.HasOne(l => l.AuditReport)
                .WithOne()
                .HasForeignKey<AuditReport>(r => r.InvestmentLeadId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditReport>(e =>
        {
            e.ToTable("audit_reports");
            e.HasKey(x => x.Id);
            e.Property(x => x.RedFlagsJson).HasColumnType("jsonb");
            e.Property(x => x.VerifiedClaimsJson).HasColumnType("jsonb");
        });

        modelBuilder.Entity<CrawlJobRecord>(e =>
        {
            e.ToTable("crawl_jobs");
            e.HasKey(x => x.Id);
        });

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(IOwnedEntity).IsAssignableFrom(entityType.ClrType))
            {
                var parameter = Expression.Parameter(entityType.ClrType, "e");
                var ownerProperty = Expression.Property(parameter, nameof(IOwnedEntity.OwnerId));
                var currentOwner = Expression.Property(Expression.Constant(this), nameof(CurrentOwnerId));
                var notNull = Expression.NotEqual(ownerProperty, Expression.Constant(null, typeof(Guid?)));
                var equalsOwner = Expression.Equal(ownerProperty, currentOwner);
                var strictUserFilter = Expression.AndAlso(notNull, equalsOwner);

                Expression body = entityType.ClrType == typeof(Campaign)
                    ? strictUserFilter
                    : Expression.OrElse(Expression.Equal(ownerProperty, Expression.Constant(null, typeof(Guid?))), strictUserFilter);

                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(Expression.Lambda(body, parameter));
            }
        }
    }
}
