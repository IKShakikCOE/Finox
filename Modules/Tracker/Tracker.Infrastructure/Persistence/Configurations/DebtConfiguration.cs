using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tracker.Domain;

namespace Tracker.Infrastructure.Persistence.Configurations;

public sealed class DebtConfiguration : IEntityTypeConfiguration<Debt>
{
    public void Configure(EntityTypeBuilder<Debt> builder)
    {
        builder.ToTable("debts");

        builder.HasKey(d => d.Id);
        builder.Property(d => d.OwnerId).IsRequired();
        builder.Property(d => d.Type).HasConversion<string>().IsRequired();
        builder.Property(d => d.Status).HasConversion<string>().IsRequired();
        builder.Property(d => d.PersonName).IsRequired().HasMaxLength(150);
        builder.Property(d => d.PersonContact).HasMaxLength(100);
        builder.Property(d => d.Amount).HasPrecision(18, 2);
        builder.Property(d => d.SettledAmount).HasPrecision(18, 2);
        builder.Property(d => d.Notes).HasMaxLength(1000);
        builder.Property<uint>("xmin").IsRowVersion();

        builder.HasIndex(d => new { d.OwnerId, d.DueDate })
            .HasDatabaseName("ix_debts_owner_id_due_date");
        builder.HasIndex(d => new { d.OwnerId, d.Status })
            .HasDatabaseName("ix_debts_owner_id_status");
    }
}
