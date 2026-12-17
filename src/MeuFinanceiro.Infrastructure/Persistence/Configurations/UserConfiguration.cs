using MeuFinanceiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeuFinanceiro.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", table =>
        {
            table.HasCheckConstraint(
                "CK_Users_PrincipalIsAnotherUser",
                "\"PrincipalUserId\" IS NULL OR \"PrincipalUserId\" <> \"Id\"");
        });
        builder.HasKey(user => user.Id);
        builder.Property(user => user.Id).ValueGeneratedNever();
        builder.Property(user => user.Name).IsRequired().HasMaxLength(User.NameMaxLength);
        builder.Property(user => user.Email).IsRequired().HasMaxLength(User.EmailMaxLength);
        builder.Property(user => user.PasswordHash).IsRequired().HasMaxLength(User.PasswordHashMaxLength);
        builder.Property(user => user.CreatedAt).IsRequired();
        builder.HasIndex(user => user.Email).IsUnique();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(user => user.PrincipalUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(user => user.PrincipalUserId);
    }
}
