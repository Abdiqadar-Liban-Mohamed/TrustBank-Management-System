using System.Linq;
using Bank_Managemenrt_System;
using Bank_Managemenrt_System.Tests.Infrastructure;
using Xunit;

namespace Bank_Managemenrt_System.Tests.Integration
{
    [Collection("Database")]
    public class SchemaAndConnectionTests
    {
        public SchemaAndConnectionTests(TestDatabaseFixture _)
        {
        }

        [Fact]
        public void TestConnection_SucceedsAgainstSqlite()
        {
            Assert.True(DataAccess.TestConnection(out var error), error);
        }

        [Fact]
        public void EnsureSchema_CreatesCoreTables()
        {
            Assert.True(DataAccess.Query("SELECT 1 FROM Users WHERE 1=0").Columns.Count > 0);
            Assert.True(DataAccess.Query("SELECT 1 FROM Accounts WHERE 1=0").Columns.Count > 0);
            Assert.True(DataAccess.Query("SELECT 1 FROM Transactions WHERE 1=0").Columns.Count > 0);
            Assert.True(DataAccess.Query("SELECT 1 FROM UserPermissions WHERE 1=0").Columns.Count > 0);
            Assert.True(DataAccess.Query("SELECT 1 FROM Loans WHERE 1=0").Columns.Count > 0);
            Assert.True(DataAccess.Query("SELECT 1 FROM LoginHistory WHERE 1=0").Columns.Count > 0);
            Assert.True(DataAccess.Query("SELECT 1 FROM AuditLogs WHERE 1=0").Columns.Count > 0);
        }
    }
}
