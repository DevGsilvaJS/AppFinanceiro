using MeuFinanceiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeuFinanceiro.Infrastructure.Persistence.Configurations;

internal sealed class FamilyMemberConfiguration : IEntityTypeConfiguration<FamilyMember>
{
    public void Configure(EntityTypeBuilder<FamilyMember> builder)
    {
        builder.ToTable("FamilyMembers", table =>
        {
            table.HasCheckConstraint(
                "CK_FamilyMembers_DistinctUsers",
                "\"UserId\" <> \"MemberUserId\"");
        });

        builder.HasKey(member => member.Id);
        builder.Property(member => member.Id).ValueGeneratedNever();
        builder.Property(member => member.UserId).IsRequired();
        builder.Property(member => member.MemberUserId).IsRequired();
        builder.Property(member => member.Relationship).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(member => member.CreatedAt).IsRequired();
        builder.Property(member => member.UpdatedAt).IsRequired();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(member => member.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(member => member.MemberUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(member => member.UserId);
        builder.HasIndex(member => member.MemberUserId).IsUnique();
    }
}
