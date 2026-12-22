using MeuFinanceiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeuFinanceiro.Infrastructure.Persistence.Configurations;

internal sealed class ThirdPartyConfiguration : IEntityTypeConfiguration<ThirdParty>
{
    public void Configure(EntityTypeBuilder<ThirdParty> builder)
    {
        builder.ToTable("ThirdParties");
        builder.HasKey(party => party.Id);
        builder.Property(party => party.Id).ValueGeneratedNever();
        builder.Property(party => party.UserId).IsRequired();
        builder.Property(party => party.Name).IsRequired().HasMaxLength(ThirdParty.NameMaxLength);
        builder.Property(party => party.NameKey).IsRequired().HasMaxLength(ThirdParty.NameMaxLength);
        builder.Property(party => party.CreatedAt).IsRequired();
        builder.Property(party => party.UpdatedAt).IsRequired();
        builder.Property(party => party.DefaultReceivingAccountId);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(party => party.DefaultReceivingAccountId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(party => party.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(party => new { party.UserId, party.NameKey }).IsUnique();
    }
}
