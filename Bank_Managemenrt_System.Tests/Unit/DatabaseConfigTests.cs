using System;
using Bank_Managemenrt_System;
using Xunit;

namespace Bank_Managemenrt_System.Tests.Unit
{
    public class DatabaseConfigTests
    {
        [Fact]
        public void GetConnectionString_UsesTestDatabaseFromConfig()
        {
            DatabaseConfig.ClearCache();
            var cs = DatabaseConfig.GetConnectionString();
            Assert.Contains("TrustBank_Test", cs, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void GetConnectionInfo_ReturnsParsedMetadata()
        {
            DatabaseConfig.ClearCache();
            var info = DatabaseConfig.GetConnectionInfo();
            Assert.Contains("TrustBank_Test", info.Database, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("localdb", info.Server, StringComparison.OrdinalIgnoreCase);
            Assert.False(info.IsProduction);
        }

        [Fact]
        public void DisplayName_IncludesDatabaseAndServer()
        {
            var info = new DatabaseConnectionInfo("myserver", "TrustBank", "Windows Authentication", false);
            Assert.Contains("TrustBank", info.DisplayName);
            Assert.Contains("myserver", info.DisplayName);
            Assert.Contains("[Dev]", info.DisplayName);
        }
    }
}
