using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

public class RequestLogConfiguration : IEntityTypeConfiguration<RequestLog>
{
    public void Configure(EntityTypeBuilder<RequestLog> builder)
    {
        builder.ToTable("request_logs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(x => x.LoggedAt).HasColumnName("logged_at");
        builder.Property(x => x.UserId).HasColumnName("user_id");
        builder.Property(x => x.EventType).HasColumnName("event_type").HasMaxLength(50);
        builder.Property(x => x.EventData).HasColumnName("event_data");

        builder.HasIndex(x => x.LoggedAt);
        builder.HasIndex(x => new { x.LoggedAt, x.EventType });
    }
}
