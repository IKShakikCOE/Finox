using System.Linq.Expressions;
using Calendar.Domain;
using Finox.Shared.Domain;
using Microsoft.EntityFrameworkCore;

namespace Calendar.Infrastructure.Persistence;

public class CalendarDbContext : DbContext
{
    private readonly ICurrentUser _currentUser;

    public CalendarDbContext(DbContextOptions<CalendarDbContext> options, ICurrentUser currentUser)
        : base(options)
    {
        _currentUser = currentUser;
    }

    public DbSet<CalendarEvent> CalendarEvents => Set<CalendarEvent>();

    public Guid? CurrentOwnerId => _currentUser.IsAuthenticated ? _currentUser.Id : null;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("calendar");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CalendarDbContext).Assembly);

        modelBuilder.Entity<CalendarEvent>().ToTable("events");

        // Shared system events (owner_id IS NULL) + strictly current user's events
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(IOwnedEntity).IsAssignableFrom(entityType.ClrType))
            {
                var parameter = Expression.Parameter(entityType.ClrType, "e");
                var ownerProperty = Expression.Property(parameter, nameof(IOwnedEntity.OwnerId));
                var currentOwner = Expression.Property(Expression.Constant(this), nameof(CurrentOwnerId));
                var isSystem = Expression.Equal(ownerProperty, Expression.Constant(null, typeof(Guid?)));
                var isMine = Expression.AndAlso(
                    Expression.NotEqual(ownerProperty, Expression.Constant(null, typeof(Guid?))),
                    Expression.Equal(ownerProperty, currentOwner));
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(Expression.Lambda(Expression.OrElse(isSystem, isMine), parameter));
            }
        }
    }
}
