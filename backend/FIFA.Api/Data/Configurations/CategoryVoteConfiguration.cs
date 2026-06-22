using FIFA.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FIFA.Api.Data.Configurations;

public class CategoryVoteConfiguration : IEntityTypeConfiguration<CategoryVote>
{
    public void Configure(EntityTypeBuilder<CategoryVote> builder)
    {
        builder.ToTable("CategoryVotes");

        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).UseIdentityColumn();

        builder.Property(v => v.PredictedAnswer).HasMaxLength(500).IsRequired();
        builder.Property(v => v.PointsAwarded).HasDefaultValue(0);
        builder.Property(v => v.VotedAt).HasDefaultValueSql("SYSDATETIMEOFFSET()");

        // Unique constraint: one vote per employee per category
        builder.HasIndex(v => new { v.EmployeeId, v.CategoryId }).IsUnique();

        // Relationships
        builder.HasOne(v => v.Employee)
            .WithMany(e => e.CategoryVotes)
            .HasForeignKey(v => v.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(v => v.Category)
            .WithMany(c => c.CategoryVotes)
            .HasForeignKey(v => v.CategoryId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
