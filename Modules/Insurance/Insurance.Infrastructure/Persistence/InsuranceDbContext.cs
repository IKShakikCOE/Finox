using Insurance.Domain;
using Microsoft.EntityFrameworkCore;

namespace Insurance.Infrastructure.Persistence;

public class InsuranceDbContext : DbContext
{
    public InsuranceDbContext(DbContextOptions<InsuranceDbContext> options) : base(options) { }

    public DbSet<InsuranceCompany> Companies => Set<InsuranceCompany>();
    public DbSet<InsuranceProduct> InsuranceProducts => Set<InsuranceProduct>();
    public DbSet<InsuranceProfile> InsuranceProfiles => Set<InsuranceProfile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("insurance");

        modelBuilder.Entity<InsuranceCompany>(c =>
        {
            c.ToTable("companies");
            c.HasKey(x => x.Id);
        });

        modelBuilder.Entity<InsuranceProduct>(p =>
        {
            p.ToTable("products");
            p.HasKey(x => x.Id);
        });

        modelBuilder.Entity<InsuranceProfile>(pr =>
        {
            pr.ToTable("profiles");
            pr.HasKey(x => x.Id);
            pr.Property(x => x.ClaimSettlementRatio).HasPrecision(6, 3);
            pr.Property(x => x.SolvencyRatio).HasPrecision(6, 3);
        });

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(InsuranceDbContext).Assembly);
    }
}
