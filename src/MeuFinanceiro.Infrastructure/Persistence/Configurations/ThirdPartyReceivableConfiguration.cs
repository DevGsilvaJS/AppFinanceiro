using MeuFinanceiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeuFinanceiro.Infrastructure.Persistence.Configurations;

internal sealed class ThirdPartyReceivableConfiguration : IEntityTypeConfiguration<ThirdPartyReceivable>
{
    public void Configure(EntityTypeBuilder<ThirdPartyReceivable> builder)
    {
        builder.ToTable("ThirdPartyReceivables");
        builder.HasKey(receivable => receivable.Id);
        builder.Property(receivable => receivable.Id).ValueGeneratedNever();
        builder.Property(receivable => receivable.UserId).IsRequired();
        builder.Property(receivable => receivable.TransactionId).IsRequired();
        builder.Property(receivable => receivable.ThirdPartyId).IsRequired();
        builder.Property(receivable => receivable.AmountDue).HasPrecision(18, 2).IsRequired();
        builder.Property(receivable => receivable.AmountReceived).HasPrecision(18, 2).IsRequired();
        builder.Property(receivable => receivable.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(receivable => receivable.CreatedAt).IsRequired();
        builder.Property(receivable => receivable.UpdatedAt).IsRequired();

        builder.HasOne<Transaction>()
            .WithMany()
            .HasForeignKey(receivable => receivable.TransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ThirdParty>()
            .WithMany()
            .HasForeignKey(receivable => receivable.ThirdPartyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(receivable => receivable.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(receivable => receivable.TransactionId).IsUnique();

        builder.HasMany(receivable => receivable.Payments)
            .WithOne()
            .HasForeignKey(payment => payment.ReceivableId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(receivable => receivable.Payments)
            .HasField("_payments")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}