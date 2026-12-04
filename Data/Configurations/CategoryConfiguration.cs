using MHMart.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MHMart.Data.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Name).IsRequired().HasMaxLength(60);
        // UX_Categories_Name_Lower (LOWER("Name") unique) is created by raw SQL in the migration (§5.4).
        // Do NOT also declare HasIndex(c => c.Name).IsUnique() — it would add a case-sensitive duplicate index.
    }
}
