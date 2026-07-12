using System.IO;
using Xunit;

namespace Bank_Managemenrt_System.Tests.Release
{
    public class WebsiteTests
    {
        private static string SolutionRoot => TestPaths.RepoRoot;

        [Fact]
        public void Website_IndexHtmlExists()
        {
            Assert.True(File.Exists(Path.Combine(SolutionRoot, "website", "index.html")));
        }

        [Fact]
        public void Website_StylesExist()
        {
            Assert.True(File.Exists(Path.Combine(SolutionRoot, "website", "css", "styles.css")));
        }

        [Fact]
        public void Website_LogoExists()
        {
            Assert.True(File.Exists(Path.Combine(SolutionRoot, "website", "assets", "logo.png")));
        }

        [Fact]
        public void Website_IndexReferencesDownloadAndVersion()
        {
            var html = File.ReadAllText(Path.Combine(SolutionRoot, "website", "index.html"));
            Assert.Contains("TrustBank", html);
            Assert.Contains("downloads/TrustBank_Setup.zip", html);
            Assert.Contains("1.0.0", html);
            Assert.Contains("Installation instructions", html, System.StringComparison.OrdinalIgnoreCase);
            Assert.Contains("support@trustbank.com", html);
        }

        [Fact]
        public void Website_DownloadExeExists()
        {
            var exe = Path.Combine(SolutionRoot, "website", "downloads", "Bank_Managemenrt_System.exe");
            Assert.True(File.Exists(exe), "Run build-release.bat to publish Bank_Managemenrt_System.exe to website/downloads.");
        }

        [Fact]
        public void Website_DownloadPackageExistsOrDocumented()
        {
            var zip = Path.Combine(SolutionRoot, "website", "downloads", "TrustBank_Setup.zip");
            Assert.True(File.Exists(zip), "Run build-release.bat to publish TrustBank_Setup.zip to website/downloads.");
        }
    }

    public class PackageFilesTests
    {
        private static string SolutionRoot => TestPaths.RepoRoot;

        [Fact]
        public void ReleaseScripts_Exist()
        {
            Assert.True(File.Exists(Path.Combine(SolutionRoot, "package-release.ps1")));
            Assert.True(File.Exists(Path.Combine(SolutionRoot, "build-release.bat")));
            Assert.True(File.Exists(Path.Combine(SolutionRoot, "serve-website.bat")));
        }

        [Fact]
        public void DatabaseConfigExample_Exists()
        {
            Assert.True(File.Exists(Path.Combine(
                SolutionRoot, "Bank_Managemenrt_System", "database.config.example")));
        }

        [Fact]
        public void SqlSchemaScript_Exists()
        {
            Assert.True(File.Exists(Path.Combine(
                SolutionRoot, "Bank_Managemenrt_System", "sql", "create_db.sql")));
        }
    }
}
