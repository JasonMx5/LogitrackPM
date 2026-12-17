using LogiTrack.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LogiTrack.Models
{
    public sealed class LogiTrackContextFactory : IDesignTimeDbContextFactory<LogiTrackContext>
    {
        public LogiTrackContext CreateDbContext(string[] args)
        {
            var connectionString = NeonConnection.GetConnectionString("DATABASE_URL_UNPOOLED");
            var options = new DbContextOptionsBuilder<LogiTrackContext>()
                .UseNpgsql(connectionString)
                .Options;
            return new LogiTrackContext(options);
        }
    }
}
