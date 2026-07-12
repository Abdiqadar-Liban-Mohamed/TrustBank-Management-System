using System.Data;
using System.Linq;
using Bank_Managemenrt_System;
using Bank_Managemenrt_System.Tests.Infrastructure;
using Xunit;

namespace Bank_Managemenrt_System.Tests.Integration
{
    [Collection("Database")]
    public class AuditAndPermissionTests
    {
        public AuditAndPermissionTests(TestDatabaseFixture _)
        {
        }

        [Fact]
        public void LogLoginAttempt_RecordsHistory()
        {
            DataAccess.LogLoginAttempt("audit_user", "Client", true);
            DataAccess.LogLoginAttempt("audit_user", "Client", false, "Invalid credentials");

            var history = DataAccess.GetRecentLoginHistory(10);
            Assert.Contains(history.Rows.Cast<DataRow>(), r => r["UserName"].ToString() == "audit_user" && (bool)r["Success"]);
            Assert.Contains(history.Rows.Cast<DataRow>(), r => r["UserName"].ToString() == "audit_user" && !(bool)r["Success"]);
            Assert.True(DataAccess.GetLoginHistoryCount() >= 2);
        }

        [Fact]
        public void LogAudit_RecordsAuditEntry()
        {
            DataAccess.LogAudit("Security", "PasswordChanged", TestDatabaseFixture.TestClientUsername, "Test audit entry");
            var logs = DataAccess.GetRecentAuditLogs(5);
            Assert.Contains(logs.Rows.Cast<DataRow>(),
                r => r["Category"].ToString() == "Security" && r["Action"].ToString() == "PasswordChanged");
        }

        [Fact]
        public void SaveUserPermissions_PersistsCustomPermissions()
        {
            var custom = new UserPermissionSet { Finance = true, Loans = true };
            DataAccess.SaveUserPermissions(TestDatabaseFixture.TestEmployeeUsername, custom);

            var loaded = DataAccess.GetUserPermissions(TestDatabaseFixture.TestEmployeeUsername);
            Assert.True(loaded.Finance && loaded.Loans);
            Assert.False(loaded.UserManagement);
        }

        [Fact]
        public void AdminCreateUser_CreatesClientWithAccount()
        {
            var account = DataAccess.AdminCreateUser(
                "newclient_test",
                "newpass1",
                "New Client Test",
                "Client",
                "Savings",
                UserPermissionSet.ClientDefaults(),
                out var error);

            Assert.Null(error);
            Assert.False(string.IsNullOrWhiteSpace(account));
            Assert.True(DataAccess.UserExists("newclient_test"));
            Assert.NotNull(DataAccess.GetAccountByNumber(account));
        }
    }
}
