using System.Linq.Expressions;
using Finox.Shared.Domain;
using Identity.Domain;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Persistence;

public class IdentityDbContext : DbContext
{
    private readonly ICurrentUser _currentUser;

    public IdentityDbContext(DbContextOptions<IdentityDbContext> options, ICurrentUser currentUser)
        : base(options)
    {
        _currentUser = currentUser;
    }

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<UserSettings> UserSettings => Set<UserSettings>();

    public Guid? CurrentOwnerId => _currentUser.IsAuthenticated ? _currentUser.Id : null;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("identity");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);

        modelBuilder.Entity<UserProfile>(e =>
        {
            e.ToTable("user_profiles");
            e.HasKey(x => x.Id);
            e.Property(x => x.OwnerId).IsRequired();
            e.Property(x => x.Country).IsRequired().HasDefaultValue("Bangladesh");
        });

        modelBuilder.Entity<UserSettings>(e =>
        {
            e.ToTable("user_settings");
            e.HasKey(x => x.Id);
            e.Property(x => x.OwnerId).IsRequired();
            e.Property(x => x.Currency).HasMaxLength(3).IsRequired().HasDefaultValue("BDT");
            e.Property(x => x.Language).IsRequired().HasDefaultValue("en");
            e.Property(x => x.DateFormat).IsRequired().HasDefaultValue("YYYY-MM-DD");
            e.Property(x => x.Timezone).IsRequired().HasDefaultValue("Asia/Dhaka");
        });

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(IOwnedEntity).IsAssignableFrom(entityType.ClrType))
            {
                var parameter = Expression.Parameter(entityType.ClrType, "e");
                var ownerProperty = Expression.Property(parameter, nameof(IOwnedEntity.OwnerId));
                var currentOwner = Expression.Property(Expression.Constant(this), nameof(CurrentOwnerId));
                var body = Expression.AndAlso(
                    Expression.NotEqual(ownerProperty, Expression.Constant(null, typeof(Guid?))),
                    Expression.Equal(ownerProperty, currentOwner));
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(Expression.Lambda(body, parameter));
            }
        }
    }
}
