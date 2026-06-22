using FIFA.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FIFA.Api.Data.Configurations;

public class MatchVoteConfiguration : IEntityTypeConfiguration<MatchVote>
{
    public void Configure(EntityTypeBuilder<MatchVote> builder)
    {
        builder.ToTable("MatchVotes");

        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).UseIdentityColumn();

        builder.Property(v => v.PredictedResult).HasMaxLength(10).IsRequired();
        builder.Property(v => v.PointsAwarded).HasDefaultValue(0);
        builder.Property(v => v.VotedAt).HasDefaultValueSql("SYSDATETIMEOFFSET()");

        // Unique constraint: one vote per employee per match
        builder.HasIndex(v => new { v.EmployeeId, v.MatchId }).IsUnique();

        // Relationships
        builder.HasOne(v => v.Employee)
            .WithMany(e => e.MatchVotes)
            .HasForeignKey(v => v.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(v => v.Match)
            .WithMany(m => m.MatchVotes)
            .HasForeignKey(v => v.MatchId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
