using FIFA.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FIFA.Api.Data.Configurations;

public class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> builder)
    {
        builder.ToTable("Teams");

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).UseIdentityColumn();

        builder.Property(t => t.ExternalId).IsRequired();
        builder.HasIndex(t => t.ExternalId).IsUnique();

        builder.Property(t => t.Name).HasMaxLength(100).IsRequired();
        builder.HasIndex(t => t.Name).IsUnique();

        builder.Property(t => t.Code).HasColumnType("char(3)").IsRequired();
        builder.HasIndex(t => t.Code).IsUnique();

        builder.Property(t => t.FlagUrl).HasMaxLength(500);
        builder.Property(t => t.Group).HasMaxLength(10);
    }
}
