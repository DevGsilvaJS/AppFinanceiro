using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeuFinanceiro.Infrastructure.Persistence.Configurations;

internal sealed class RecurringEntryConfiguration : IEntityTypeConfiguration<RecurringEntry>
{
    public void Configure(EntityTypeBuilder<RecurringEntry> builder)
    {
        builder.ToTable("RecurringEntries", table =>
        {
            table.HasCheckConstraint("CK_RecurringEntries_Amount_Positive", "\"Amount\" > 0");
            table.HasCheckConstraint("CK_RecurringEntries_PostingDay", "\"PostingDay\" BETWEEN 1 AND 31");
            table.HasCheckConstraint(
                "CK_RecurringEntries_Account",
                """
                ("Type" = 'Expense' AND "AccountId" IS NOT NULL)
                OR ("Type" = 'Income' AND "AccountId" IS NULL)
                """);
        });

        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.Property(entry => entry.UserId).IsRequired();
        builder.Property(entry => entry.CategoryId).IsRequired();
        builder.Property(entry => entry.Description).IsRequired().HasMaxLength(Transaction.DescriptionMaxLength);
        builder.Property(entry => entry.Amount).HasPrecision(Money.Precision, Money.Scale).IsRequired();
        builder.Property(entry => entry.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(entry => entry.PostingDay).IsRequired();
        builder.Property(entry => entry.StartsOn).IsRequired();
        builder.Property(entry => entry.Notes).HasMaxLength(Transaction.NotesMaxLength);
        builder.Property(entry => entry.CreatedByUserId).IsRequired();
        builder.Property(entry => entry.IsActive).IsRequired();
        builder.Property(entry => entry.CreatedAt).IsRequired();
        builder.Property(entry => entry.UpdatedAt).IsRequired();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(entry => entry.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(entry => entry.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(entry => entry.AccountId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(entry => entry.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(entry => entry.UserId);
        builder.HasIndex(entry => entry.AccountId);
        builder.HasIndex(entry => entry.CategoryId);
        builder.HasIndex(entry => entry.CreatedByUserId);
    }
}
