using MeuFinanceiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeuFinanceiro.Infrastructure.Persistence.Configurations;

internal sealed class RecurringOccurrenceConfiguration : IEntityTypeConfiguration<RecurringOccurrence>
{
    public void Configure(EntityTypeBuilder<RecurringOccurrence> builder)
    {
        builder.ToTable("RecurringOccurrences", table =>
        {
            table.HasCheckConstraint("CK_RecurringOccurrences_Month", "\"Month\" BETWEEN 1 AND 12");
            table.HasCheckConstraint(
                "CK_RecurringOccurrences_Posted",
                """
                ("Status" = 'Pending' AND "TransactionId" IS NULL)
                OR ("Status" = 'Posted' AND "TransactionId" IS NOT NULL AND "AccountId" IS NOT NULL)
                """);
        });

        builder.HasKey(occurrence => occurrence.Id);
        builder.Property(occurrence => occurrence.Id).ValueGeneratedNever();
        builder.Property(occurrence => occurrence.UserId).IsRequired();
        builder.Property(occurrence => occurrence.RecurringEntryId).IsRequired();
        builder.Property(occurrence => occurrence.Year).IsRequired();
        builder.Property(occurrence => occurrence.Month).IsRequired();
        builder.Property(occurrence => occurrence.DueDate).IsRequired();
        builder.Property(occurrence => occurrence.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(occurrence => occurrence.CreatedAt).IsRequired();
        builder.Property(occurrence => occurrence.UpdatedAt).IsRequired();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(occurrence => occurrence.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<RecurringEntry>()
            .WithMany()
            .HasForeignKey(occurrence => occurrence.RecurringEntryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Transaction>()
            .WithMany()
            .HasForeignKey(occurrence => occurrence.TransactionId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(occurrence => occurrence.AccountId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(occurrence => new { occurrence.RecurringEntryId, occurrence.Year, occurrence.Month })
            .IsUnique();
        builder.HasIndex(occurrence => new { occurrence.UserId, occurrence.Year, occurrence.Month });
        builder.HasIndex(occurrence => occurrence.TransactionId);
        builder.HasIndex(occurrence => occurrence.AccountId);
    }
}
