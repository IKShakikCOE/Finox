using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tracker.Domain;

namespace Tracker.Infrastructure.Persistence.Configurations;

public sealed class FinancialNoteConfiguration : IEntityTypeConfiguration<FinancialNote>
{
    public void Configure(EntityTypeBuilder<FinancialNote> builder)
    {
        builder.ToTable("financial_notes");

        builder.HasKey(n => n.Id);
        builder.Property(n => n.OwnerId).IsRequired();
        builder.Property(n => n.Category).HasConversion<string>().IsRequired();
        builder.Property(n => n.Priority).HasConversion<string>().IsRequired();
        builder.Property(n => n.Title).IsRequired().HasMaxLength(200);
        builder.Property(n => n.Content).IsRequired().HasMaxLength(5000);

        builder.HasIndex(n => new { n.OwnerId, n.DueDate })
            .HasDatabaseName("ix_financial_notes_owner_id_due_date");
        builder.HasIndex(n => new { n.OwnerId, n.Category })
            .HasDatabaseName("ix_financial_notes_owner_id_category");
    }
}
