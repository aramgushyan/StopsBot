using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

public class DailyMetricConfiguration : IEntityTypeConfiguration<DailyMetric>
{
    public void Configure(EntityTypeBuilder<DailyMetric> builder)
    {
        builder.ToTable("daily_metrics");
        builder.HasKey(x => x.Date);
        builder.Property(x => x.Date).HasColumnName("date");
        builder.Property(x => x.RequestCount).HasColumnName("request_count");
        builder.Property(x => x.UniqueUserCount).HasColumnName("unique_user_count");
    }
}
