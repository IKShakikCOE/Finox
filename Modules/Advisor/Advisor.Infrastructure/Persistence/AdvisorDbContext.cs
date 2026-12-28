using System.Linq.Expressions;
using Advisor.Domain;
using Finox.Shared.Domain;
using Microsoft.EntityFrameworkCore;

namespace Advisor.Infrastructure.Persistence;

public class AdvisorDbContext : DbContext
{
    private readonly ICurrentUser _currentUser;

    public AdvisorDbContext(DbContextOptions<AdvisorDbContext> options, ICurrentUser currentUser)
        : base(options)
    {
        _currentUser = currentUser;
    }

    public DbSet<AdvisorConversation> Conversations => Set<AdvisorConversation>();
    public DbSet<AdvisorMessage> AdvisorMessages => Set<AdvisorMessage>();

    public Guid? CurrentOwnerId => _currentUser.IsAuthenticated ? _currentUser.Id : null;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("advisor");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AdvisorDbContext).Assembly);

        modelBuilder.Entity<AdvisorConversation>(e =>
        {
            e.ToTable("conversations");
            e.HasKey(x => x.Id);
            e.Property(x => x.OwnerId).IsRequired();
        });

        modelBuilder.Entity<AdvisorMessage>(e =>
        {
            e.ToTable("messages");
            e.HasKey(x => x.Id);
            e.Property(x => x.OwnerId).IsRequired();
            e.HasOne<AdvisorConversation>()
                .WithMany()
                .HasForeignKey(x => x.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);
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
