using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeuFinanceiro.Infrastructure.Persistence.Configurations;

internal sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("Transactions", table =>
        {
            table.HasCheckConstraint("CK_Transactions_Amount_Positive", "\"Amount\" > 0");
            table.HasCheckConstraint(
                "CK_Transactions_Funding",
                """
                ("AccountId" IS NOT NULL AND "CreditCardId" IS NULL AND "InstallmentCount" = 1 AND "InstallmentNumber" = 1 AND "InstallmentGroupId" IS NULL)
                OR ("AccountId" IS NULL AND "CreditCardId" IS NOT NULL AND "Type" = 'Expense' AND "InstallmentCount" BETWEEN 1 AND 24 AND "InstallmentNumber" BETWEEN 1 AND "InstallmentCount" AND (("InstallmentCount" = 1 AND "InstallmentGroupId" IS NULL) OR ("InstallmentCount" > 1 AND "InstallmentGroupId" IS NOT NULL)))
                """);
            table.HasCheckConstraint(
                "CK_Transactions_ThirdParty",
                "\"ThirdPartyId\" IS NULL OR \"CreditCardId\" IS NOT NULL");
        });

        builder.HasKey(transaction => transaction.Id);
        builder.Property(transaction => transaction.Id).ValueGeneratedNever();
        builder.Property(transaction => transaction.UserId).IsRequired();
        builder.Property(transaction => transaction.CreatedByUserId).IsRequired();
        builder.Property(transaction => transaction.CategoryId).IsRequired();
        builder.Property(transaction => transaction.Description).IsRequired().HasMaxLength(Transaction.DescriptionMaxLength);
        builder.Property(transaction => transaction.Amount).HasPrecision(Money.Precision, Money.Scale).IsRequired();
        builder.Property(transaction => transaction.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(transaction => transaction.Date).IsRequired();
        builder.Property(transaction => transaction.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(transaction => transaction.Notes).HasMaxLength(Transaction.NotesMaxLength);
        builder.Property(transaction => transaction.InstallmentNumber).IsRequired();
        builder.Property(transaction => transaction.InstallmentCount).IsRequired();
        builder.Property(transaction => transaction.CreatedAt).IsRequired();
        builder.Property(transaction => transaction.UpdatedAt).IsRequired();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(transaction => transaction.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(transaction => transaction.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(transaction => transaction.AccountId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<CreditCard>()
            .WithMany()
            .HasForeignKey(transaction => transaction.CreditCardId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(transaction => transaction.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ThirdParty>()
            .WithMany()
            .HasForeignKey(transaction => transaction.ThirdPartyId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(transaction => transaction.CreatedByUserId);
        builder.HasIndex(transaction => transaction.AccountId);
        builder.HasIndex(transaction => transaction.CreditCardId);
        builder.HasIndex(transaction => transaction.ThirdPartyId);
        builder.HasIndex(transaction => transaction.InstallmentGroupId);
        builder.HasIndex(transaction => transaction.CategoryId);
        builder.HasIndex(transaction => new { transaction.UserId, transaction.Date });
    }
}
