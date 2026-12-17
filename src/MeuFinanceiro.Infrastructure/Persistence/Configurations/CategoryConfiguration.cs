using MeuFinanceiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeuFinanceiro.Infrastructure.Persistence.Configurations;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");
        builder.HasKey(category => category.Id);
        builder.Property(category => category.Id).ValueGeneratedNever();
        builder.Property(category => category.UserId).IsRequired();
        builder.Property(category => category.Name).IsRequired().HasMaxLength(Category.NameMaxLength);
        builder.Property(category => category.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(category => category.Color).IsRequired().HasMaxLength(7);
        builder.Property(category => category.Icon).IsRequired().HasMaxLength(Category.IconMaxLength);
        builder.Property(category => category.IsActive).IsRequired();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(category => category.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(category => new { category.UserId, category.Type, category.Name }).IsUnique();
    }
}
