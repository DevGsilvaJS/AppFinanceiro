using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeuFinanceiro.Infrastructure.Persistence.Configurations;

internal sealed class CreditCardConfiguration : IEntityTypeConfiguration<CreditCard>
{
    public void Configure(EntityTypeBuilder<CreditCard> builder)
    {
        builder.ToTable("CreditCards", table =>
        {
            table.HasCheckConstraint("CK_CreditCards_Limit_Positive", "\"Limit\" > 0");
            table.HasCheckConstraint(
                "CK_CreditCards_ClosingDay",
                $"\"ClosingDay\" BETWEEN {CreditCard.MinDay} AND {CreditCard.MaxDay}");
            table.HasCheckConstraint(
                "CK_CreditCards_DueDay",
                $"\"DueDay\" BETWEEN {CreditCard.MinDay} AND {CreditCard.MaxDay}");
        });

        builder.HasKey(card => card.Id);
        builder.Property(card => card.Id).ValueGeneratedNever();
        builder.Property(card => card.UserId).IsRequired();
        builder.Property(card => card.Name).IsRequired().HasMaxLength(CreditCard.NameMaxLength);
        builder.Property(card => card.Color).IsRequired().HasMaxLength(7);
        builder.Property(card => card.Limit).HasPrecision(Money.Precision, Money.Scale).IsRequired();
        builder.Property(card => card.ClosingDay).IsRequired();
        builder.Property(card => card.DueDay).IsRequired();
        builder.Property(card => card.PriorClosingDay);
        builder.Property(card => card.PriorDueDay);
        builder.Property(card => card.ScheduleEffectiveYear);
        builder.Property(card => card.ScheduleEffectiveMonth);
        builder.Property(card => card.CreatedAt).IsRequired();
        builder.Property(card => card.IsActive).IsRequired();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(card => card.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(card => card.UserId);
    }
}
