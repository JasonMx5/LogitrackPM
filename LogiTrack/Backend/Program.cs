using System;
using System.Linq;
using LogiTrack.Infrastructure;
using LogiTrack.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace LogiTrack
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var migrateOnly = args.Any(argument =>
                string.Equals(argument, "--migrate-only", StringComparison.Ordinal));
            var connectionVariable = migrateOnly ? "DATABASE_URL_UNPOOLED" : "DATABASE_URL";
            var connectionString = NeonConnection.GetConnectionString(connectionVariable);
            Environment.SetEnvironmentVariable("LOGITRACK_CONNECTION_STRING", connectionString);

            var hostArgs = args
                .Where(argument => !string.Equals(argument, "--migrate-only", StringComparison.Ordinal))
                .ToArray();

            using (var host = CreateHostBuilder(hostArgs).Build())
            {
                if (migrateOnly)
                {
                    using (var scope = host.Services.CreateScope())
                    {
                        var context = scope.ServiceProvider.GetRequiredService<LogiTrackContext>();
                        context.Database.Migrate();
                    }

                    return;
                }

                host.Run();
            }
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .ConfigureWebHostDefaults(webHost => webHost.UseStartup<Startup>());
    }
}
