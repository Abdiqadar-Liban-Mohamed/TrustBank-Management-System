using System;
using System.IO;
using System.Windows.Forms;

namespace Bank_Managemenrt_System
{
    /// <summary>Ensures the SQLite data folder exists before first connection.</summary>
    public static class LocalDbBootstrap
    {
        public static void EnsureStarted()
        {
            try
            {
                var path = DatabaseConfig.GetDatabaseFilePath();
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);
            }
            catch
            {
                // EnsureSchema will surface a clear error if the folder cannot be created.
            }
        }

        public static string FriendlyConnectionHelp(Exception ex)
        {
            var path = "(unknown)";
            try { path = DatabaseConfig.GetDatabaseFilePath(); } catch { }

            return
                "TrustBank could not open its database file.\r\n\r\n" +
                (ex?.Message ?? "Unknown error") +
                "\r\n\r\nDatabase file:\r\n" + path +
                "\r\n\r\nEasy fix:\r\n" +
                "1. Install with TrustBank_Setup.exe from https://trusstbank.netlify.app/\r\n" +
                "2. Open TrustBank from the Start Menu shortcut\r\n" +
                "3. Sign in with admin / admin123\r\n\r\n" +
                "No SQL Server or LocalDB is required — TrustBank uses a built-in SQLite file.";
        }
    }
}
