using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace Infrastructure
{
    public class BusDbContext : DbContext
    {
        public DbSet<FavStops> FavStops { get; set; }

        public DbSet<DailyMetric> DailyMetrics { get; set; }

        public DbSet<RequestLog> RequestLogs { get; set; }

        public BusDbContext(DbContextOptions options) : base(options)
        { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        }
    }
}
