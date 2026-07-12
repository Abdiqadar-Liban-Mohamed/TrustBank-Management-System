using System;
using System.Configuration;
using System.IO;

namespace Bank_Managemenrt_System
{
    /// <summary>
    /// SQLite-only configuration. Database file lives in LocalAppData so every new PC
    /// works after install with zero SQL Server / LocalDB setup.
    /// </summary>
    public static class DatabaseConfig
    {
        private static string _cachedConnectionString;
        private static DatabaseConnectionInfo _cachedInfo;

        public static bool IsProductionMode =>
            string.Equals(GetAppSetting("DatabaseProfile"), "Production", StringComparison.OrdinalIgnoreCase);

        public static bool ShouldSeedSampleData
        {
            get
            {
                var value = GetAppSetting("SeedSampleData");
                if (!string.IsNullOrWhiteSpace(value))
                    return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
                return true;
            }
        }

        public static string GetDatabaseFilePath()
        {
            var custom = GetAppSetting("SqliteDatabasePath");
            if (!string.IsNullOrWhiteSpace(custom))
            {
                var expanded = Environment.ExpandEnvironmentVariables(custom.Trim());
                var dir = Path.GetDirectoryName(expanded);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);
                return expanded;
            }

            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TrustBank");
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, "TrustBank.db");
        }

        public static string GetConnectionString()
        {
            if (!string.IsNullOrEmpty(_cachedConnectionString))
                return _cachedConnectionString;

            var path = GetDatabaseFilePath();
            _cachedConnectionString = "Data Source=" + path;
            _cachedInfo = new DatabaseConnectionInfo("SQLite", path, "File", IsProductionMode);
            return _cachedConnectionString;
        }

        public static DatabaseConnectionInfo GetConnectionInfo()
        {
            if (_cachedInfo == null)
                GetConnectionString();
            return _cachedInfo ?? new DatabaseConnectionInfo("SQLite", "(unknown)", "File", IsProductionMode);
        }

        public static void ClearCache()
        {
            _cachedConnectionString = null;
            _cachedInfo = null;
        }

        private static string GetAppSetting(string key) =>
            ConfigurationManager.AppSettings[key];
    }

    public sealed class DatabaseConnectionInfo
    {
        public DatabaseConnectionInfo(string server, string database, string authentication, bool isProduction)
        {
            Server = server;
            Database = database;
            Authentication = authentication;
            IsProduction = isProduction;
        }

        public string Server { get; }
        public string Database { get; }
        public string Authentication { get; }
        public bool IsProduction { get; }

        public string DisplayName =>
            $"SQLite @ {Database}{(IsProduction ? " [Prod]" : " [Dev]")}";
    }
}
