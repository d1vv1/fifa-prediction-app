using FIFA.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FIFA.Api.Data.Configurations;

public class MatchConfiguration : IEntityTypeConfiguration<Match>
{
    public void Configure(EntityTypeBuilder<Match> builder)
    {
        builder.ToTable("Matches", t =>
        {
            t.HasCheckConstraint("CK_Matches_DifferentTeams", "[HomeTeamId] <> [AwayTeamId]");
        });

        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).UseIdentityColumn();

        builder.Property(m => m.ExternalId).IsRequired();
        builder.HasIndex(m => m.ExternalId).IsUnique();

        builder.Property(m => m.Stage).HasMaxLength(20).IsRequired();
        builder.Property(m => m.Group).HasMaxLength(10);
        builder.Property(m => m.KickoffUtc).IsRequired();
        builder.Property(m => m.TimeZoneId).HasMaxLength(100).HasDefaultValue("UTC");
        builder.Property(m => m.Result).HasMaxLength(10);
        builder.Property(m => m.Status).HasMaxLength(20).HasDefaultValue("SCHEDULED");
        builder.Property(m => m.PointsValue).HasDefaultValue(3);

        // IsLocked is a C# computed property, ignore for EF mapping
        builder.Ignore(m => m.IsLocked);

        // Relationships
        builder.HasOne(m => m.HomeTeam)
            .WithMany(t => t.HomeMatches)
            .HasForeignKey(m => m.HomeTeamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.AwayTeam)
            .WithMany(t => t.AwayMatches)
            .HasForeignKey(m => m.AwayTeamId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
