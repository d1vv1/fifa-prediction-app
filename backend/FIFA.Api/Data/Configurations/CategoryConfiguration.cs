using FIFA.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FIFA.Api.Data.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).UseIdentityColumn();

        builder.Property(c => c.Name).HasMaxLength(200).IsRequired();
        builder.Property(c => c.Description).HasMaxLength(1000);
        builder.Property(c => c.AnswerType).HasMaxLength(20).IsRequired();
        builder.Property(c => c.PointsValue).HasDefaultValue(5);
        builder.Property(c => c.LockAtUtc).IsRequired();
        builder.Property(c => c.CorrectAnswer).HasMaxLength(500);

        // IsLocked is a C# computed property
        builder.Ignore(c => c.IsLocked);
    }
}
