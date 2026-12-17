using System;
using System.IO;
using DotNetEnv;
using Npgsql;

namespace LogiTrack.Infrastructure
{
    public static class NeonConnection
    {
        private static bool _environmentFilesLoaded;

        public static string GetConnectionString(string variableName)
        {
            LoadEnvironmentFiles();

            var url = Environment.GetEnvironmentVariable(variableName);
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new InvalidOperationException(
                    $"Set {variableName} in the environment or in .env.local.");
            }

            if (!url.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase) &&
                !url.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase))
            {
                return url;
            }

            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri))
            {
                throw new InvalidOperationException($"{variableName} must be a valid PostgreSQL URL.");
            }

            var userInfo = uri.UserInfo.Split(new[] { ':' }, 2);
            var database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'));
            if (userInfo.Length != 2 || string.IsNullOrWhiteSpace(database))
            {
                throw new InvalidOperationException(
                    $"{variableName} must include a database, username, and password.");
            }

            return new NpgsqlConnectionStringBuilder
            {
                Host = uri.Host,
                Port = uri.IsDefaultPort || uri.Port < 1 ? 5432 : uri.Port,
                Database = database,
                Username = Uri.UnescapeDataString(userInfo[0]),
                Password = Uri.UnescapeDataString(userInfo[1]),
                SslMode = SslMode.VerifyFull,
                ChannelBinding = ChannelBinding.Require
            }.ConnectionString;
        }

        public static void LoadEnvironmentFiles()
        {
            if (_environmentFilesLoaded)
            {
                return;
            }

            var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (directory != null)
            {
                var localEnv = Path.Combine(directory.FullName, ".env.local");
                var env = Path.Combine(directory.FullName, ".env");
                if (File.Exists(localEnv) || File.Exists(env))
                {
                    Env.NoClobber().LoadMulti(new[] { localEnv, env });
                    _environmentFilesLoaded = true;
                    return;
                }

                directory = directory.Parent;
            }

            Env.NoClobber().LoadMulti(new[] { ".env.local", ".env" });
            _environmentFilesLoaded = true;
        }
    }
}
