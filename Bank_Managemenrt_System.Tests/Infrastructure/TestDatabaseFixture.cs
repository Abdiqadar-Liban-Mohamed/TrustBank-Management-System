using System;
using System.IO;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Bank_Managemenrt_System.Tests.Infrastructure
{
    public sealed class TestDatabaseFixture : IDisposable
    {
        public const string TestClientUsername = "test_client";
        public const string TestClientPassword = "testpass1";
        public const string TestClientFullName = "Test Client User";
        public const string TestClientAccount = "10999001";

        public const string TestClient2Account = "10999002";
        public const string TestEmployeeUsername = "test_employee";
        public const string TestAdminUsername = "test_admin";

        private static readonly string TestDbPath = Path.Combine(
            Path.GetTempPath(), "TrustBankTests", "TrustBank_Test.db");

        public TestDatabaseFixture()
        {
            EnsureTestDatabaseExists();
            DatabaseConfig.ClearCache();
            DataAccess.EnsureSchema();
            ResetAndSeed();
        }

        public static void EnsureTestDatabaseExists()
        {
            var dir = Path.GetDirectoryName(TestDbPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            if (File.Exists(TestDbPath))
                File.Delete(TestDbPath);
        }

        private static void ResetAndSeed()
        {
            DataAccess.Execute("DELETE FROM LoginHistory");
            DataAccess.Execute("DELETE FROM AuditLogs");
            DataAccess.Execute("DELETE FROM LedgerEntries");
            DataAccess.Execute("DELETE FROM ApprovalRequests");
            DataAccess.Execute("DELETE FROM Transactions");
            DataAccess.Execute("DELETE FROM Loans");
            DataAccess.Execute("DELETE FROM UserPermissions");
            DataAccess.Execute("DELETE FROM Accounts");
            DataAccess.Execute("DELETE FROM Users");

            DataAccess.Execute(
                "INSERT INTO Users (UserName, PasswordHash, Role, FullName, IsDisabled) VALUES (@u, @p, @r, @n, 0)",
                new SqliteParameter("@u", TestAdminUsername),
                new SqliteParameter("@p", PasswordHasher.Hash("adminpass")),
                new SqliteParameter("@r", "Admin"),
                new SqliteParameter("@n", "Test Admin"));

            DataAccess.Execute(
                "INSERT INTO Users (UserName, PasswordHash, Role, FullName, IsDisabled) VALUES (@u, @p, @r, @n, 0)",
                new SqliteParameter("@u", TestEmployeeUsername),
                new SqliteParameter("@p", PasswordHasher.Hash("emppass1")),
                new SqliteParameter("@r", "Employee"),
                new SqliteParameter("@n", "Test Employee"));

            DataAccess.Execute(
                "INSERT INTO Users (UserName, PasswordHash, Role, FullName, IsDisabled) VALUES (@u, @p, @r, @n, 0)",
                new SqliteParameter("@u", TestClientUsername),
                new SqliteParameter("@p", PasswordHasher.Hash(TestClientPassword)),
                new SqliteParameter("@r", "Client"),
                new SqliteParameter("@n", TestClientFullName));

            DataAccess.Execute(
                "INSERT INTO Accounts (FullName, AccountNumber, AccountType, Balance, Status) VALUES (@n, @a, 'Savings', @b, 'Active')",
                new SqliteParameter("@n", TestClientFullName),
                new SqliteParameter("@a", TestClientAccount),
                new SqliteParameter("@b", 1000m));

            DataAccess.Execute(
                "INSERT INTO Accounts (FullName, AccountNumber, AccountType, Balance, Status) VALUES (@n, @a, 'Current', @b, 'Active')",
                new SqliteParameter("@n", TestClientFullName),
                new SqliteParameter("@a", TestClient2Account),
                new SqliteParameter("@b", 500m));

            DataAccess.SaveUserPermissions(TestAdminUsername, UserPermissionSet.AdminAll());
            DataAccess.SaveUserPermissions(TestEmployeeUsername, UserPermissionSet.EmployeeDefaults());
            DataAccess.SaveUserPermissions(TestClientUsername, UserPermissionSet.ClientDefaults());

            DataAccess.Execute(@"
INSERT INTO Loans (LoanId, ClientName, AccountNumber, LoanAmount, PaidAmount, RemainingBalance, Status, DueDate)
VALUES ('LN-TEST01', @client, @acct, 2000, 500, 1500, 'Active', date('now','+2 months'))",
                new SqliteParameter("@client", TestClientFullName),
                new SqliteParameter("@acct", TestClientAccount));
        }

        public void Dispose()
        {
            DatabaseConfig.ClearCache();
        }
    }

    [CollectionDefinition("Database")]
    public class DatabaseCollection : ICollectionFixture<TestDatabaseFixture>
    {
    }
}
