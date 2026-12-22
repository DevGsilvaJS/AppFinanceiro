using MeuFinanceiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeuFinanceiro.Infrastructure.Persistence.Configurations;

internal sealed class ThirdPartyReceivablePaymentConfiguration : IEntityTypeConfiguration<ThirdPartyReceivablePayment>
{
    public void Configure(EntityTypeBuilder<ThirdPartyReceivablePayment> builder)
    {
        builder.ToTable("ThirdPartyReceivablePayments");
        builder.HasKey(payment => payment.Id);
        builder.Property(payment => payment.Id).ValueGeneratedNever();
        builder.Property(payment => payment.ReceivableId).IsRequired();
        builder.Property(payment => payment.UserId).IsRequired();
        builder.Property(payment => payment.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(payment => payment.ReceivedAt).IsRequired();
        builder.Property(payment => payment.AccountId).IsRequired();
        builder.Property(payment => payment.IncomeTransactionId).IsRequired();
        builder.Property(payment => payment.CreatedAt).IsRequired();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(payment => payment.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(payment => payment.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Transaction>()
            .WithMany()
            .HasForeignKey(payment => payment.IncomeTransactionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}