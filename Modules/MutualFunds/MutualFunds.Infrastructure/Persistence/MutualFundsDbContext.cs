using Microsoft.EntityFrameworkCore;
using MutualFunds.Domain;

namespace MutualFunds.Infrastructure.Persistence;

public class MutualFundsDbContext : DbContext
{
    public MutualFundsDbContext(DbContextOptions<MutualFundsDbContext> options) : base(options) { }

    public DbSet<AMC> Amcs => Set<AMC>();
    public DbSet<MutualFund> MutualFunds => Set<MutualFund>();
    public DbSet<AMCProfile> AmcProfiles => Set<AMCProfile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("mutual_funds");

        modelBuilder.Entity<AMC>(a =>
        {
            a.ToTable("amcs");
            a.HasKey(x => x.Id);
        });

        modelBuilder.Entity<MutualFund>(mf =>
        {
            mf.ToTable("funds");
            mf.HasKey(x => x.Id);
            mf.Property(x => x.Nav).HasPrecision(18, 6);
            mf.Property(x => x.ReturnRate1Y).HasPrecision(6, 3);
            mf.Property(x => x.ReturnRate3Y).HasPrecision(6, 3);
            mf.Property(x => x.ReturnRate5Y).HasPrecision(6, 3);
            mf.Property(x => x.ExpenseRatio).HasPrecision(6, 3);
            mf.Property(x => x.MinInvestment).HasPrecision(18, 2);
        });

        modelBuilder.Entity<AMCProfile>(ap =>
        {
            ap.ToTable("amc_profiles");
            ap.HasKey(x => x.Id);
        });

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MutualFundsDbContext).Assembly);
    }
}
