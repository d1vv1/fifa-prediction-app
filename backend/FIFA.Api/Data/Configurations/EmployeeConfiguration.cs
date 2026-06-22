using FIFA.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FIFA.Api.Data.Configurations;

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employees");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).UseIdentityColumn();

        builder.Property(e => e.EntraObjectId).HasMaxLength(36).IsRequired();
        builder.HasIndex(e => e.EntraObjectId).IsUnique();

        builder.Property(e => e.DisplayName).HasMaxLength(200).IsRequired();

        builder.Property(e => e.Email).HasMaxLength(320).IsRequired();
        builder.HasIndex(e => e.Email).IsUnique();

        builder.Property(e => e.AvatarUrl).HasMaxLength(500);

        builder.Property(e => e.IsAdmin).HasDefaultValue(false);
        builder.Property(e => e.CreatedAt).HasDefaultValueSql("SYSDATETIMEOFFSET()");
    }
}
