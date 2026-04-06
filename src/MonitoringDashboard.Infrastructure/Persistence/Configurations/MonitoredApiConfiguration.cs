using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MonitoringDashboard.Domain.Entities;

namespace MonitoringDashboard.Infrastructure.Persistence.Configurations;

public class MonitoredApiConfiguration : IEntityTypeConfiguration<MonitoredApi>
{
    public void Configure(EntityTypeBuilder<MonitoredApi> builder)
    {
        builder.ToTable("MonitoredApi");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Url)
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(x => x.HttpMethod)
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(x => x.IntervalSeconds)
            .HasDefaultValue(60);

        builder.Property(x => x.TimeoutSeconds)
            .HasDefaultValue(10);

        builder.Property(x => x.CreatedAtUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .IsRequired();

        builder.HasIndex(x => new { x.Url, x.HttpMethod })
            .IsUnique();

        builder.HasMany(x => x.Logs)
            .WithOne(x => x.MonitoredApi)
            .HasForeignKey(x => x.MonitoredApiId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
