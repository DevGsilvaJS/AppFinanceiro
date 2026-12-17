using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeuFinanceiro.Infrastructure.Persistence.Configurations;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("Accounts");
        builder.HasKey(account => account.Id);
        builder.Property(account => account.Id).ValueGeneratedNever();
        builder.Property(account => account.UserId).IsRequired();
        builder.Property(account => account.Name).IsRequired().HasMaxLength(Account.NameMaxLength);
        builder.Property(account => account.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(account => account.Agency).HasMaxLength(Account.AgencyMaxLength);
        builder.Property(account => account.AccountNumber).HasMaxLength(Account.AccountNumberMaxLength);
        builder.Property(account => account.InitialBalance).HasPrecision(Money.Precision, Money.Scale).IsRequired();
        builder.Property(account => account.CreatedAt).IsRequired();
        builder.Property(account => account.IsActive).IsRequired();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(account => account.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(account => account.UserId);
    }
}
