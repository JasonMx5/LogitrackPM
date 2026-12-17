using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LogiTrack.Models
{
    public sealed class LogiTrackContextFactory : IDesignTimeDbContextFactory<LogiTrackContext>
    {
        public LogiTrackContext CreateDbContext(string[] args)
        {
            var options = new DbContextOptionsBuilder<LogiTrackContext>().Options;
            return new LogiTrackContext(options);
        }
    }
}
