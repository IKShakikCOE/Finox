using Bank.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bank.Infrastructure.Persistence;

public class BankDbContext : DbContext
{
    public BankDbContext(DbContextOptions<BankDbContext> options) : base(options) { }

    public DbSet<BankEntity> Banks => Set<BankEntity>();
    public DbSet<BankProduct> BankProducts => Set<BankProduct>();
    public DbSet<BankProfile> BankProfiles => Set<BankProfile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("bank");

        modelBuilder.Entity<BankEntity>(b =>
        {
            b.ToTable("banks");
            b.HasKey(x => x.Id);
        });

        modelBuilder.Entity<BankProduct>(p =>
        {
            p.ToTable("products");
            p.HasKey(x => x.Id);
            p.Property(x => x.InterestRate).HasPrecision(6, 3);
            p.Property(x => x.MinDeposit).HasPrecision(18, 2);
        });

        modelBuilder.Entity<BankProfile>(pr =>
        {
            pr.ToTable("profiles");
            pr.HasKey(x => x.Id);
            pr.Property(x => x.NplRatio).HasPrecision(6, 3);
        });

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BankDbContext).Assembly);
    }
}
