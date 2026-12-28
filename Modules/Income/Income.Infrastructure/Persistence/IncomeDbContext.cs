using System.Linq.Expressions;
using Finox.Shared.Domain;
using Income.Domain;
using Microsoft.EntityFrameworkCore;

namespace Income.Infrastructure.Persistence;

public class IncomeDbContext : DbContext
{
    private readonly ICurrentUser _currentUser;

    public IncomeDbContext(DbContextOptions<IncomeDbContext> options, ICurrentUser currentUser)
        : base(options)
    {
        _currentUser = currentUser;
    }

    public DbSet<IncomeRecord> IncomeRecords => Set<IncomeRecord>();
    public DbSet<EmploymentHistory> EmploymentHistories => Set<EmploymentHistory>();
    public DbSet<EmploymentSalaryPhase> EmploymentSalaryPhases => Set<EmploymentSalaryPhase>();
    public DbSet<SalaryBreakdownProfile> SalaryBreakdownProfiles => Set<SalaryBreakdownProfile>();

    public Guid? CurrentOwnerId => _currentUser.IsAuthenticated ? _currentUser.Id : null;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("income");

        modelBuilder.Entity<IncomeRecord>(e =>
        {
            e.ToTable("income_records");
            e.HasKey(x => x.Id);
            e.Property(x => x.Category).HasConversion<string>().IsRequired();
            e.Property(x => x.Frequency).HasConversion<string>().IsRequired();
            e.Property(x => x.Status).HasConversion<string>().IsRequired();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.MonthlyAmount).HasPrecision(18, 2);
            e.Property(x => x.PrincipalAmount).HasPrecision(18, 2);
            e.Property(x => x.InterestRate).HasPrecision(6, 3);
            e.Property(x => x.ExchangeRate).HasPrecision(18, 6);
            e.Property(x => x.BdtEquivalent).HasPrecision(18, 2);
            e.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            e.Property(x => x.OwnerId).IsRequired();

            e.HasOne(x => x.LinkedEmployment)
                .WithMany()
                .HasForeignKey(x => x.LinkedEmploymentId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasQueryFilter(x => x.OwnerId != null && x.OwnerId == CurrentOwnerId && x.DeletedAt == null);
        });

        modelBuilder.Entity<EmploymentHistory>(e =>
        {
            e.ToTable("employment_histories");
            e.HasKey(x => x.Id);
            e.Property(x => x.StartSalary).HasPrecision(18, 2);
            e.Property(x => x.FinalSalary).HasPrecision(18, 2);
            e.Property(x => x.TotalEarnedOverride).HasPrecision(18, 2);
            e.Property(x => x.OwnerId).IsRequired();

            e.HasMany(x => x.SalaryPhases)
                .WithOne(p => p.Employment)
                .HasForeignKey(p => p.EmploymentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<EmploymentSalaryPhase>(e =>
        {
            e.ToTable("employment_salary_phases");
            e.HasKey(x => x.Id);
            e.Property(x => x.MonthlySalary).HasPrecision(18, 2);
            e.Property(x => x.OwnerId).IsRequired();
        });

        modelBuilder.Entity<SalaryBreakdownProfile>(e =>
        {
            e.ToTable("salary_breakdown_profiles");
            e.HasKey(x => x.Id);
            e.Property(x => x.BasicSalary).HasPrecision(18, 2);
            e.Property(x => x.HouseRent).HasPrecision(18, 2);
            e.Property(x => x.MedicalAllowance).HasPrecision(18, 2);
            e.Property(x => x.ConveyanceAllowance).HasPrecision(18, 2);
            e.Property(x => x.FestivalBonus).HasPrecision(18, 2);
            e.Property(x => x.ProvidentFundDeduction).HasPrecision(18, 2);
            e.Property(x => x.OwnerId).IsRequired();
        });

        // Strict per-user isolation on remaining IOwnedEntity types
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.ClrType == typeof(IncomeRecord)) continue;
            if (typeof(IOwnedEntity).IsAssignableFrom(entityType.ClrType))
            {
                var param = Expression.Parameter(entityType.ClrType, "e");
                var ownerProp = Expression.Property(param, nameof(IOwnedEntity.OwnerId));
                var currentOwner = Expression.Property(Expression.Constant(this), nameof(CurrentOwnerId));
                var body = Expression.AndAlso(
                    Expression.NotEqual(ownerProp, Expression.Constant(null, typeof(Guid?))),
                    Expression.Equal(ownerProp, currentOwner));
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(Expression.Lambda(body, param));
            }
        }
    }
}
