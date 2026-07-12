using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

namespace Bank_Managemenrt_System
{
    public static partial class DataAccess
    {
        private static void LogDbError(string sql, SqliteParameter[] parameters, Exception ex)
        {
            try
            {
                string paramNames;
                if (parameters == null)
                {
                    paramNames = "(null)";
                }
                else
                {
                    var parts = new string[parameters.Length];
                    for (int i = 0; i < parameters.Length; i++)
                    {
                        var p = parameters[i];
                        if (p == null)
                            parts[i] = "(null)";
                        else
                            parts[i] = p.ParameterName + "=" + (p.Value == null ? "NULL" : p.Value.ToString());
                    }
                    paramNames = string.Join(", ", parts);
                }

                var logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "db_error.log");
                File.AppendAllText(logPath,
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] DB ERROR\nSQL: {sql}\nParams: {paramNames}\nException: {ex}\n\n");
            }
            catch { }
        }

        private static string GetConnectionString() => DatabaseConfig.GetConnectionString();

        public static void EnsureSchema()
        {
            EnsureCoreTables();
            EnsureAuditTables();
            EnsureLoansSchema();
            EnsurePhase2Schema();

            Execute("UPDATE Transactions SET HandledBy='employee' WHERE HandledBy IN ('Employee01', 'employee01')");

            if (DatabaseConfig.ShouldSeedSampleData)
            {
                EnsureSampleAccounts();
                EnsureSampleTransactions();
            }

            EnsureDefaultUsers();
            EnsureDefaultClientAccount();
            EnsureDemoWorkflowData();

            if (!DatabaseConfig.IsProductionMode)
                PurgeTransactionsBefore(new DateTime(2026, 7, 9));

            Execute(@"
UPDATE Accounts
SET AccountType = CASE
    WHEN lower(trim(AccountType)) = 'current' THEN 'Current'
    ELSE 'Savings'
END");

            EnsureUserPermissionSeeds();
            EnsureClientDepositWithdrawPermissions();
            if (DatabaseConfig.ShouldSeedSampleData)
                EnsureSampleLoans();

            UpgradePlaintextPasswordHashes();
            BackfillAccountOwners();
        }

        private static void EnsureClientDepositWithdrawPermissions()
        {
            Execute(@"
UPDATE UserPermissions
SET Deposits = 1, Withdrawals = 1
WHERE UserName IN (SELECT UserName FROM Users WHERE Role = 'Client')
  AND (Deposits = 0 OR Withdrawals = 0)");
        }

        private static void EnsureDefaultClientAccount()
        {
            var user = Query("SELECT TOP 1 FullName FROM Users WHERE UserName='client' AND Role='Client'");
            if (user.Rows.Count == 0) return;
            var fullName = user.Rows[0]["FullName"]?.ToString() ?? "Ahmed Ali";
            var exists = Query(
                "SELECT COUNT(1) FROM Accounts WHERE FullName=@n",
                new SqliteParameter("@n", fullName));
            if (exists.Rows.Count > 0 && Convert.ToInt32(exists.Rows[0][0]) > 0)
                return;
            SeedAccount(fullName, GenerateUniqueAccountNumber(), "Savings", 0);
        }

        /// <summary>
        /// Seeds a small, idempotent demo set (3 of each) so Finance/workflow screens show real numbers.
        /// </summary>
        private static void EnsureDemoWorkflowData()
        {
            // 3 client users
            SeedUser("client", "client123", "Client", "Ahmed Ali");
            SeedUser("client2", "client123", "Client", "Sarah Omar");
            SeedUser("client3", "client123", "Client", "John Peter");

            // 3 accounts (mix of Savings + Current)
            SeedAccount("Ahmed Ali", "10023456", "Savings", 1000m);
            SeedAccount("Sarah Omar", "10087541", "Current", 500m);
            SeedAccount("John Peter", "10012458", "Savings", 750m);

            // 3 deposits, 3 withdrawals, 3 transfers (today)
            SeedDemoTransaction("DEMO-DEP-01", "10023456", "Ahmed Ali", "Deposit", 300m, null, null);
            SeedDemoTransaction("DEMO-DEP-02", "10087541", "Sarah Omar", "Deposit", 200m, null, null);
            SeedDemoTransaction("DEMO-DEP-03", "10012458", "John Peter", "Deposit", 150m, null, null);

            SeedDemoTransaction("DEMO-WDR-01", "10023456", "Ahmed Ali", "Withdraw", 50m, null, null);
            SeedDemoTransaction("DEMO-WDR-02", "10087541", "Sarah Omar", "Withdraw", 25m, null, null);
            SeedDemoTransaction("DEMO-WDR-03", "10012458", "John Peter", "Withdraw", 40m, null, null);

            SeedDemoTransaction("DEMO-TRF-01", "10023456", "Ahmed Ali", "Transfer", 100m, "10087541", "Out");
            SeedDemoTransaction("DEMO-TRF-02", "10087541", "Sarah Omar", "Transfer", 75m, "10012458", "Out");
            SeedDemoTransaction("DEMO-TRF-03", "10012458", "John Peter", "Transfer", 60m, "10023456", "Out");

            // Matching inbound transfer legs for history clarity
            SeedDemoTransaction("DEMO-TRF-01B", "10087541", "Sarah Omar", "Transfer", 100m, "10023456", "In");
            SeedDemoTransaction("DEMO-TRF-02B", "10012458", "John Peter", "Transfer", 75m, "10087541", "In");
            SeedDemoTransaction("DEMO-TRF-03B", "10023456", "Ahmed Ali", "Transfer", 60m, "10012458", "In");

            // 3 active loans
            EnsureLoansSchema();
            SeedLoan("LN-DEMO-01", "Ahmed Ali", "10023456", 2000m, 500m, 1500m, "Active", DateTime.Today.AddMonths(2), "Hassan Ali", "Land deed");
            SeedLoan("LN-DEMO-02", "Sarah Omar", "10087541", 1200m, 200m, 1000m, "Active", DateTime.Today.AddMonths(3), "Omar Said", null);
            SeedLoan("LN-DEMO-03", "John Peter", "10012458", 800m, 0m, 800m, "Pending", DateTime.Today.AddMonths(1), null, "Vehicle registration");

            // Permissions for demo clients
            foreach (var username in new[] { "client", "client2", "client3" })
            {
                var exists = Query("SELECT COUNT(1) FROM UserPermissions WHERE UserName=@u", new SqliteParameter("@u", username));
                if (exists.Rows.Count > 0 && Convert.ToInt32(exists.Rows[0][0]) > 0)
                    continue;
                SaveUserPermissions(username, UserPermissionSet.ClientDefaults());
            }
        }

        private static void SeedDemoTransaction(
            string tid,
            string accountNumber,
            string customer,
            string type,
            decimal amount,
            string relatedAccount,
            string transferDirection)
        {
            var exists = Query("SELECT COUNT(1) FROM Transactions WHERE TransactionId=@tid", new SqliteParameter("@tid", tid));
            if (exists.Rows.Count > 0 && Convert.ToInt32(exists.Rows[0][0]) > 0)
                return;
            Execute(
                "INSERT INTO Transactions (TransactionId, AccountNumber, CustomerName, Type, Amount, Status, HandledBy, RelatedAccountNumber, TransferDirection, CreatedAt) " +
                "VALUES (@tid, @acct, @cust, @type, @amt, 'Completed', 'employee', @related, @dir, datetime('now','localtime'))",
                new SqliteParameter("@tid", tid),
                new SqliteParameter("@acct", accountNumber),
                new SqliteParameter("@cust", customer),
                new SqliteParameter("@type", type),
                new SqliteParameter("@amt", amount),
                new SqliteParameter("@related", (object)relatedAccount ?? DBNull.Value),
                new SqliteParameter("@dir", (object)transferDirection ?? DBNull.Value));
        }

        private static void EnsureCoreTables()
        {
            Execute(@"
CREATE TABLE IF NOT EXISTS Users (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    UserName TEXT NOT NULL UNIQUE,
    PasswordHash TEXT NOT NULL,
    Role TEXT NOT NULL,
    FullName TEXT NULL,
    IsDisabled INTEGER NOT NULL DEFAULT 0,
    FailedLoginCount INTEGER NOT NULL DEFAULT 0,
    LockoutEndUtc TEXT NULL,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now','localtime'))
)");

            Execute(@"
CREATE TABLE IF NOT EXISTS Accounts (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    FullName TEXT NOT NULL,
    AccountNumber TEXT NOT NULL UNIQUE,
    AccountType TEXT NOT NULL,
    Balance REAL NOT NULL DEFAULT 0,
    Status TEXT NOT NULL DEFAULT 'Active',
    OwnerUserName TEXT NULL
)");

            Execute(@"
CREATE TABLE IF NOT EXISTS Transactions (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TransactionId TEXT NOT NULL,
    AccountNumber TEXT NOT NULL,
    CustomerName TEXT NOT NULL,
    Type TEXT NOT NULL,
    Amount REAL NOT NULL,
    Status TEXT NOT NULL DEFAULT 'Completed',
    HandledBy TEXT NULL,
    RelatedAccountNumber TEXT NULL,
    TransferDirection TEXT NULL,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now','localtime'))
)");

            Execute(@"
CREATE TABLE IF NOT EXISTS UserPermissions (
    UserName TEXT NOT NULL PRIMARY KEY,
    Finance INTEGER NOT NULL DEFAULT 0,
    Loans INTEGER NOT NULL DEFAULT 0,
    Deposits INTEGER NOT NULL DEFAULT 0,
    Withdrawals INTEGER NOT NULL DEFAULT 0,
    Transfers INTEGER NOT NULL DEFAULT 0,
    Reports INTEGER NOT NULL DEFAULT 0,
    UserManagement INTEGER NOT NULL DEFAULT 0
)");
        }

        private static void EnsureAuditTables()
        {
            Execute(@"
CREATE TABLE IF NOT EXISTS LoginHistory (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    UserName TEXT NOT NULL,
    Role TEXT NULL,
    Success INTEGER NOT NULL,
    FailureReason TEXT NULL,
    ClientMachine TEXT NULL,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now','localtime'))
)");
            Execute("CREATE INDEX IF NOT EXISTS IX_LoginHistory_CreatedAt ON LoginHistory (CreatedAt DESC)");

            Execute(@"
CREATE TABLE IF NOT EXISTS AuditLogs (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Category TEXT NOT NULL,
    Action TEXT NOT NULL,
    UserName TEXT NULL,
    Details TEXT NULL,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now','localtime'))
)");
            Execute("CREATE INDEX IF NOT EXISTS IX_AuditLogs_CreatedAt ON AuditLogs (CreatedAt DESC)");
        }

        public static void LogLoginAttempt(string username, string role, bool success, string failureReason = null)
        {
            try
            {
                Execute(
                    "INSERT INTO LoginHistory (UserName, Role, Success, FailureReason, ClientMachine, CreatedAt) " +
                    "VALUES (@u, @r, @s, @reason, @machine, GETDATE())",
                    new SqliteParameter("@u", username ?? string.Empty),
                    new SqliteParameter("@r", (object)role ?? DBNull.Value),
                    new SqliteParameter("@s", success),
                    new SqliteParameter("@reason", (object)failureReason ?? DBNull.Value),
                    new SqliteParameter("@machine", Environment.MachineName));
            }
            catch { }
        }

        public static void LogAudit(string category, string action, string username, string details = null)
        {
            try
            {
                Execute(
                    "INSERT INTO AuditLogs (Category, Action, UserName, Details, CreatedAt) " +
                    "VALUES (@cat, @act, @u, @det, GETDATE())",
                    new SqliteParameter("@cat", category ?? "General"),
                    new SqliteParameter("@act", action ?? "Unknown"),
                    new SqliteParameter("@u", (object)username ?? DBNull.Value),
                    new SqliteParameter("@det", (object)details ?? DBNull.Value));
            }
            catch { }
        }

        public static DataTable GetRecentLoginHistory(int limit = 50)
        {
            var safeLimit = Math.Max(1, Math.Min(limit, 500));
            return Query(
                $"SELECT TOP {safeLimit} UserName, Role, Success, FailureReason, ClientMachine, CreatedAt " +
                "FROM LoginHistory ORDER BY CreatedAt DESC");
        }

        public static DataTable GetRecentAuditLogs(int limit = 50)
        {
            var safeLimit = Math.Max(1, Math.Min(limit, 500));
            return Query(
                $"SELECT TOP {safeLimit} Category, Action, UserName, Details, CreatedAt " +
                "FROM AuditLogs ORDER BY CreatedAt DESC");
        }

        public static int GetLoginHistoryCount(bool successOnly = false)
        {
            return successOnly
                ? ScalarInt("SELECT COUNT(1) FROM LoginHistory WHERE Success=1")
                : ScalarInt("SELECT COUNT(1) FROM LoginHistory");
        }

        private static void EnsureLoansSchema()
        {
            Execute(@"
CREATE TABLE IF NOT EXISTS Loans (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    LoanId TEXT NOT NULL UNIQUE,
    ClientName TEXT NOT NULL,
    AccountNumber TEXT NOT NULL,
    LoanAmount REAL NOT NULL,
    PaidAmount REAL NOT NULL DEFAULT 0,
    RemainingBalance REAL NOT NULL,
    Status TEXT NOT NULL DEFAULT 'Active',
    DueDate TEXT NOT NULL,
    Guarantor TEXT NULL,
    Collateral TEXT NULL,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now','localtime'))
)");
        }

        private static void EnsureSampleLoans()
        {
            SeedLoan("LN-10001", "Ahmed Ali", "10023456", 3000m, 750m, 2250m, "Active", new DateTime(2026, 8, 15), "Hassan Ali", "Land deed - Block 12");
            SeedLoan("LN-10002", "Sarah Omar", "10087541", 2000m, 500m, 1500m, "Active", new DateTime(2026, 9, 1), "Omar Said", null);
            SeedLoan("LN-10003", "John Peter", "10012458", 5000m, 5000m, 0m, "Paid", new DateTime(2026, 6, 1), null, "Vehicle registration");
            SeedLoan("LN-10004", "Fatima Khan", "10099887", 8000m, 2000m, 6000m, "Active", new DateTime(2026, 7, 20), null, "Gold jewelry - 50g");
            SeedLoan("LN-10005", "Fatima Hassan", "100002", 1500m, 0m, 1500m, "Pending", new DateTime(2026, 10, 1), "Ali Hassan", "Savings account pledge");
            SeedLoan("LN-10006", "Ahmed Ali", "10023456", 1200m, 200m, 1000m, "Overdue", new DateTime(2026, 5, 30), "Hassan Ali", null);
        }

        private static void SeedLoan(string loanId, string client, string account, decimal amount, decimal paid, decimal remaining,
            string status, DateTime dueDate, string guarantor, string collateral)
        {
            var exists = Query("SELECT COUNT(1) FROM Loans WHERE LoanId=@id", new SqliteParameter("@id", loanId));
            if (exists.Rows.Count > 0 && Convert.ToInt32(exists.Rows[0][0]) > 0)
                return;
            Execute(
                "INSERT INTO Loans (LoanId, ClientName, AccountNumber, LoanAmount, PaidAmount, RemainingBalance, Status, DueDate, Guarantor, Collateral) " +
                "VALUES (@id, @client, @acct, @amt, @paid, @rem, @status, @due, @guar, @coll)",
                new SqliteParameter("@id", loanId),
                new SqliteParameter("@client", client),
                new SqliteParameter("@acct", account),
                new SqliteParameter("@amt", amount),
                new SqliteParameter("@paid", paid),
                new SqliteParameter("@rem", remaining),
                new SqliteParameter("@status", status),
                new SqliteParameter("@due", dueDate.ToString("yyyy-MM-dd")),
                new SqliteParameter("@guar", (object)guarantor ?? DBNull.Value),
                new SqliteParameter("@coll", (object)collateral ?? DBNull.Value));
        }

        /// <summary>Remove transaction history before the given date (start of day).</summary>
        public static void PurgeTransactionsBefore(DateTime cutoffDate)
        {
            Execute(
                "DELETE FROM dbo.Transactions WHERE CAST(CreatedAt AS DATE) < @cutoff",
                new SqliteParameter("@cutoff", cutoffDate.Date));
        }

        public static bool AuthenticateUser(string username, string password, string role)
        {
            return TryAuthenticate(username, password, role, out _);
        }

        public static bool TryAuthenticate(string username, string password, string role, out string error)
        {
            error = null;
            username = username?.Trim();
            password = password?.Trim();
            role = role?.Trim();

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(role))
            {
                error = "Please enter username and password.";
                return false;
            }

            var dt = Query(
                "SELECT TOP 1 PasswordHash, ISNULL(IsDisabled,0) AS IsDisabled, " +
                "ISNULL(FailedLoginCount,0) AS FailedLoginCount, LockoutEndUtc " +
                "FROM Users WHERE UserName=@u AND Role=@r",
                new SqliteParameter("@u", username),
                new SqliteParameter("@r", role));

            if (dt.Rows.Count == 0)
            {
                error = "Invalid username, password, or role.";
                return false;
            }

            var row = dt.Rows[0];
            if (Convert.ToBoolean(row["IsDisabled"]))
            {
                error = "This account has been disabled. Contact an administrator.";
                return false;
            }

            if (row["LockoutEndUtc"] != DBNull.Value)
            {
                var lockoutEnd = Convert.ToDateTime(row["LockoutEndUtc"]);
                if (lockoutEnd > DateTime.UtcNow)
                {
                    var mins = Math.Max(1, (int)Math.Ceiling((lockoutEnd - DateTime.UtcNow).TotalMinutes));
                    error = $"Account locked after too many failed attempts. Try again in {mins} minute(s).";
                    return false;
                }
            }

            var stored = row["PasswordHash"]?.ToString() ?? "";
            if (!PasswordHasher.Verify(password, stored))
            {
                RegisterFailedLogin(username);
                error = "Invalid username, password, or role.";
                return false;
            }

            ClearFailedLogins(username);
            if (!PasswordHasher.IsHashed(stored))
            {
                Execute(
                    "UPDATE Users SET PasswordHash=@p WHERE UserName=@u",
                    new SqliteParameter("@p", PasswordHasher.Hash(password)),
                    new SqliteParameter("@u", username));
            }

            return true;
        }

        public static bool VerifyPassword(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                return false;

            var dt = Query(
                "SELECT TOP 1 PasswordHash FROM Users WHERE UserName=@u AND ISNULL(IsDisabled,0)=0",
                new SqliteParameter("@u", username.Trim()));
            if (dt.Rows.Count == 0) return false;

            var stored = dt.Rows[0]["PasswordHash"]?.ToString() ?? "";
            if (!PasswordHasher.Verify(password.Trim(), stored))
                return false;

            if (!PasswordHasher.IsHashed(stored))
            {
                Execute(
                    "UPDATE Users SET PasswordHash=@p WHERE UserName=@u",
                    new SqliteParameter("@p", PasswordHasher.Hash(password.Trim())),
                    new SqliteParameter("@u", username.Trim()));
            }

            return true;
        }

        private static void RegisterFailedLogin(string username)
        {
            Execute(
                "UPDATE Users SET FailedLoginCount = ISNULL(FailedLoginCount,0) + 1 WHERE UserName=@u",
                new SqliteParameter("@u", username));

            var dt = Query(
                "SELECT ISNULL(FailedLoginCount,0) FROM Users WHERE UserName=@u",
                new SqliteParameter("@u", username));
            if (dt.Rows.Count == 0) return;

            var fails = Convert.ToInt32(dt.Rows[0][0]);
            if (fails < SecurityPolicy.MaxFailedLogins) return;

            Execute(
                "UPDATE Users SET LockoutEndUtc=@until WHERE UserName=@u",
                new SqliteParameter("@until", DateTime.UtcNow.AddMinutes(SecurityPolicy.LockoutMinutes)),
                new SqliteParameter("@u", username));
            LogAudit("Security", "AccountLockout", username,
                $"Locked for {SecurityPolicy.LockoutMinutes} minutes after {fails} failed logins");
        }

        private static void ClearFailedLogins(string username)
        {
            Execute(
                "UPDATE Users SET FailedLoginCount=0, LockoutEndUtc=NULL WHERE UserName=@u",
                new SqliteParameter("@u", username));
        }

        public static string GetUserFullName(string username)
        {
            var dt = Query("SELECT FullName FROM Users WHERE UserName=@u", new SqliteParameter("@u", username));
            return dt.Rows.Count > 0 ? dt.Rows[0]["FullName"]?.ToString() : username;
        }

        public static DataRow GetUserByUsername(string username)
        {
            var dt = Query(
                "SELECT TOP 1 UserName, FullName, Role, CreatedAt FROM Users WHERE UserName=@u",
                new SqliteParameter("@u", username));
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public static bool UserExists(string username)
        {
            var dt = Query("SELECT COUNT(1) FROM Users WHERE UserName=@u", new SqliteParameter("@u", username));
            return dt.Rows.Count > 0 && Convert.ToInt32(dt.Rows[0][0]) > 0;
        }

        public static string GetUserRole(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return null;
            var dt = Query("SELECT Role FROM Users WHERE UserName=@u", new SqliteParameter("@u", username.Trim()));
            return dt.Rows.Count > 0 ? dt.Rows[0]["Role"]?.ToString() : null;
        }

        public static string GetRoleDisplayName(string role)
        {
            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase)) return "Administrator";
            if (string.Equals(role, "Employee", StringComparison.OrdinalIgnoreCase)) return "Employee";
            if (string.Equals(role, "Client", StringComparison.OrdinalIgnoreCase)) return "Client";
            return role;
        }

        public static bool ChangePassword(string username, string currentPassword, string newPassword, out string error)
        {
            error = null;
            username = username?.Trim();
            currentPassword = currentPassword?.Trim();
            newPassword = newPassword?.Trim();

            if (string.IsNullOrEmpty(username))
            {
                error = "You must be logged in to change your password.";
                return false;
            }

            if (string.IsNullOrEmpty(currentPassword) || string.IsNullOrEmpty(newPassword))
            {
                error = "Please fill in all password fields.";
                return false;
            }

            if (!SecurityPolicy.TryValidateNewPassword(newPassword, out error))
                return false;

            if (!VerifyPassword(username, currentPassword))
            {
                error = "Current password is incorrect.";
                return false;
            }

            if (currentPassword == newPassword)
            {
                error = "New password must be different from your current password.";
                return false;
            }

            var rows = Execute(
                "UPDATE Users SET PasswordHash=@p WHERE UserName=@u",
                new SqliteParameter("@p", PasswordHasher.Hash(newPassword)),
                new SqliteParameter("@u", username));

            if (rows == 0)
            {
                error = "Unable to update password. Please try again.";
                return false;
            }

            LogAudit("Security", "PasswordChanged", username, "User changed their password");
            return true;
        }

        public static string RegisterCustomer(string username, string password, string fullName, string accountType, out string error)
        {
            error = null;
            username = username?.Trim();
            password = password?.Trim();
            fullName = fullName?.Trim();
            accountType = AccountTypeHelper.Normalize(accountType);

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(fullName))
            {
                error = "Please fill in full name, username and password.";
                return null;
            }

            if (!SecurityPolicy.TryValidateNewPassword(password, out error))
                return null;

            if (UserExists(username))
            {
                error = "This username is already taken. Choose another one.";
                return null;
            }

            var accountNumber = GenerateUniqueAccountNumber();

            Execute(
                "INSERT INTO Users (UserName, PasswordHash, Role, FullName) VALUES (@u, @p, 'Client', @n)",
                new SqliteParameter("@u", username),
                new SqliteParameter("@p", PasswordHasher.Hash(password)),
                new SqliteParameter("@n", fullName));

            Execute(
                "INSERT INTO Accounts (FullName, AccountNumber, AccountType, Balance, Status, OwnerUserName) VALUES (@n, @a, @t, 0, 'Active', @owner)",
                new SqliteParameter("@n", fullName),
                new SqliteParameter("@a", accountNumber),
                new SqliteParameter("@t", accountType),
                new SqliteParameter("@owner", username));

            return accountNumber;
        }

        public static string RegisterUser(string username, string password, string fullName, string role, string accountType, decimal initialDeposit, out string error)
        {
            error = null;
            username = username?.Trim();
            password = password?.Trim();
            fullName = fullName?.Trim();
            role = role?.Trim();
            accountType = AccountTypeHelper.Normalize(accountType);

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(fullName) || string.IsNullOrEmpty(role))
            {
                error = "Please fill in all required fields.";
                return null;
            }

            if (password.Length < 6)
            {
                error = "Password must be at least 6 characters.";
                return null;
            }

            var normalizedRole = role.Equals("Employee", StringComparison.OrdinalIgnoreCase) ? "Employee"
                : role.Equals("Client", StringComparison.OrdinalIgnoreCase) || role.Equals("Customer", StringComparison.OrdinalIgnoreCase) ? "Client"
                : null;

            if (normalizedRole == null)
            {
                error = "Role must be Employee or Client.";
                return null;
            }

            if (UserExists(username))
            {
                error = "This username is already taken.";
                return null;
            }

            if (!SecurityPolicy.TryValidateNewPassword(password, out error))
                return null;

            Execute(
                "INSERT INTO Users (UserName, PasswordHash, Role, FullName) VALUES (@u, @p, @r, @n)",
                new SqliteParameter("@u", username),
                new SqliteParameter("@p", PasswordHasher.Hash(password)),
                new SqliteParameter("@r", normalizedRole),
                new SqliteParameter("@n", fullName));

            if (normalizedRole != "Client")
                return null;

            var accountNumber = GenerateUniqueAccountNumber();
            Execute(
                "INSERT INTO Accounts (FullName, AccountNumber, AccountType, Balance, Status, OwnerUserName) VALUES (@n, @a, @t, @b, 'Active', @owner)",
                new SqliteParameter("@n", fullName),
                new SqliteParameter("@a", accountNumber),
                new SqliteParameter("@t", accountType),
                new SqliteParameter("@b", initialDeposit),
                new SqliteParameter("@owner", username));
            return accountNumber;
        }

        public static DataRow GetAccountByNumber(string accountNumber)
        {
            var dt = Query("SELECT * FROM Accounts WHERE AccountNumber=@a", new SqliteParameter("@a", accountNumber));
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public static DataRow GetUserByFullName(string fullName)
        {
            var dt = Query("SELECT TOP 1 * FROM Users WHERE FullName=@n", new SqliteParameter("@n", fullName));
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public static DataTable GetCustomerTransactions(string accountNumber, int limit = 10)
        {
            return Query(
                $"SELECT TOP {limit} TransactionId, Type, Amount, Status, HandledBy, CreatedAt FROM Transactions WHERE AccountNumber=@a ORDER BY CreatedAt DESC",
                new SqliteParameter("@a", accountNumber));
        }

        public static DataTable GetAccountTransactions(string accountNumber)
        {
            return Query(
                "SELECT TransactionId, CustomerName, AccountNumber, Type, Amount, Status, HandledBy, CreatedAt, RelatedAccountNumber, TransferDirection " +
                "FROM Transactions WHERE AccountNumber=@a ORDER BY CreatedAt DESC",
                new SqliteParameter("@a", accountNumber));
        }

        public static string GenerateUniqueAccountNumber()
        {
            var random = new Random();
            for (int i = 0; i < 20; i++)
            {
                var number = "10" + random.Next(100000, 999999).ToString();
                var exists = Query("SELECT COUNT(1) FROM Accounts WHERE AccountNumber=@a", new SqliteParameter("@a", number));
                if (exists.Rows.Count > 0 && Convert.ToInt32(exists.Rows[0][0]) == 0)
                    return number;
            }
            return DateTime.Now.ToString("10yyMMddHHmm");
        }

        public static void EnsureDefaultUsers()
        {
            SeedUser("admin", "admin123", "Admin", "Administrator");
            SeedUser("employee", "employee123", "Employee", "Employee01");
            SeedUser("client", "client123", "Client", "Ahmed Ali");
        }

        private static void SeedUser(string user, string pass, string role, string name)
        {
            Execute(
                "INSERT OR IGNORE INTO Users (UserName, PasswordHash, Role, FullName) VALUES (@user, @pass, @role, @name)",
                new SqliteParameter("@user", user),
                new SqliteParameter("@pass", PasswordHasher.Hash(pass)),
                new SqliteParameter("@role", role),
                new SqliteParameter("@name", name));
        }

        private static void EnsureSampleAccounts()
        {
            SeedAccount("Ahmed Ali", "10023456", "Savings", 5750m);
            SeedAccount("Sarah Omar", "10087541", "Current", 3200m);
            SeedAccount("John Peter", "10012458", "Savings", 1800m);
            SeedAccount("Fatima Khan", "10099887", "Savings", 12000m);
            SeedAccount("Fatima Hassan", "100002", "Current", 2500m);
        }

        private static void SeedAccount(string name, string number, string type, decimal balance)
        {
            Execute(
                "INSERT OR IGNORE INTO Accounts (FullName, AccountNumber, AccountType, Balance, Status) VALUES (@name, @n, @type, @bal, 'Active')",
                new SqliteParameter("@name", name),
                new SqliteParameter("@n", number),
                new SqliteParameter("@type", type),
                new SqliteParameter("@bal", balance));
        }

        private static void EnsureSampleTransactions()
        {
            SeedTransaction("TXN-10001", "10023456", "Ahmed Ali", "Deposit", 500m, "Completed", "employee");
            SeedTransaction("TXN-10002", "10087541", "Sarah Omar", "Withdraw", 200m, "Completed", "employee");
            SeedTransaction("TXN-10003", "10012458", "John Peter", "Transfer", 1000m, "Pending", "employee");
            SeedTransaction("TXN-10004", "10099887", "Fatima Khan", "Deposit", 750m, "Completed", "employee");
            SeedTransaction("TXN-10005", "10023456", "Ahmed Ali", "Transfer", 250m, "Completed", "employee");
            SeedTransaction("TXN-10006", "10087541", "Sarah Omar", "Deposit", 1200m, "Completed", "employee");
            SeedTransaction("TXN-10007", "10012458", "John Peter", "Withdraw", 150m, "Completed", "employee");
        }

        private static void SeedTransaction(string tid, string acct, string customer, string type, decimal amount, string status, string handledBy)
        {
            Execute(
                "" +
                "INSERT INTO dbo.Transactions (TransactionId, AccountNumber, CustomerName, Type, Amount, Status, HandledBy, CreatedAt) " +
                "VALUES (@tid, @acct, @cust, @type, @amt, @status, @by, GETDATE())",
                new SqliteParameter("@tid", tid),
                new SqliteParameter("@acct", acct),
                new SqliteParameter("@cust", customer),
                new SqliteParameter("@type", type),
                new SqliteParameter("@amt", amount),
                new SqliteParameter("@status", status),
                new SqliteParameter("@by", handledBy));
        }

        public static void LogTransaction(
            string accountNumber,
            string customerName,
            string type,
            decimal amount,
            string handledBy,
            string status = "Completed",
            string relatedAccountNumber = null,
            string transferDirection = null)
        {
            var tid = GenerateTransactionId();
            Execute(
                "INSERT INTO Transactions (TransactionId, AccountNumber, CustomerName, Type, Amount, Status, HandledBy, RelatedAccountNumber, TransferDirection, CreatedAt) " +
                "VALUES (@tid, @acct, @cust, @type, @amt, @status, @by, @related, @dir, GETDATE())",
                new SqliteParameter("@tid", tid),
                new SqliteParameter("@acct", accountNumber),
                new SqliteParameter("@cust", customerName),
                new SqliteParameter("@type", type),
                new SqliteParameter("@amt", amount),
                new SqliteParameter("@status", status),
                new SqliteParameter("@by", handledBy),
                new SqliteParameter("@related", (object)relatedAccountNumber ?? DBNull.Value),
                new SqliteParameter("@dir", (object)transferDirection ?? DBNull.Value));
        }

        public static void LogTransfer(string sourceAccount, string sourceName, string destinationAccount, string destinationName, decimal amount, string handledBy, string status = "Completed")
        {
            LogTransaction(sourceAccount, sourceName, "Transfer", amount, handledBy, status, destinationAccount, "Out");
            LogTransaction(destinationAccount, destinationName, "Transfer", amount, handledBy, status, sourceAccount, "In");
        }

        public static string GetTransactionActor(string handledBy = null)
        {
            if (!string.IsNullOrWhiteSpace(handledBy))
                return handledBy.Trim();
            return string.IsNullOrWhiteSpace(Session.Username) ? "system" : Session.Username.Trim();
        }

        public static bool ProcessDeposit(string accountNumber, decimal amount, string handledBy, out string error)
            => ProcessDepositCore(accountNumber, amount, handledBy, skipApproval: false, out error);

        internal static bool ProcessDepositCore(string accountNumber, decimal amount, string handledBy, bool skipApproval, out string error)
        {
            error = null;
            accountNumber = accountNumber?.Trim();
            handledBy = GetTransactionActor(handledBy);

            if (!ValidateTransactionAmount(amount, out error))
                return false;
            if (string.IsNullOrEmpty(accountNumber))
            {
                error = "Please select a valid account.";
                return false;
            }

            if (!skipApproval && RequiresApproval(amount))
            {
                var id = CreateApprovalRequest("Deposit", accountNumber, null, amount, handledBy);
                error = $"Amount requires approval (threshold {SecurityPolicy.LargeAmountApprovalThreshold:C}). Request {id} submitted.";
                return false;
            }

            try
            {
                using (var conn = new SqliteConnection(GetConnectionString()))
                {
                    conn.Open();
                    using (var tx = conn.BeginTransaction())
                    {
                        var account = LockAccount(conn, tx, accountNumber);
                        if (!ValidateActiveAccountSnapshot(account, out error))
                        {
                            tx.Rollback();
                            return false;
                        }

                        UpdateBalance(conn, tx, accountNumber, amount);
                        var tid = InsertTransactionRecordReturningId(conn, tx, accountNumber, account.FullName, "Deposit", amount, handledBy);
                        PostLedgerPair(conn, tx, tid, "CASH", accountNumber, amount, "Deposit " + tid, handledBy);
                        tx.Commit();
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                error = "Deposit could not be completed. Please try again.";
                LogDbError("ProcessDeposit", null, ex);
                return false;
            }
        }

        public static bool ProcessWithdraw(string accountNumber, decimal amount, string handledBy, out string error)
            => ProcessWithdrawCore(accountNumber, amount, handledBy, skipApproval: false, out error);

        internal static bool ProcessWithdrawCore(string accountNumber, decimal amount, string handledBy, bool skipApproval, out string error)
        {
            error = null;
            accountNumber = accountNumber?.Trim();
            handledBy = GetTransactionActor(handledBy);

            if (!ValidateTransactionAmount(amount, out error))
                return false;
            if (string.IsNullOrEmpty(accountNumber))
            {
                error = "Please select a valid account.";
                return false;
            }

            if (!skipApproval && RequiresApproval(amount))
            {
                var id = CreateApprovalRequest("Withdraw", accountNumber, null, amount, handledBy);
                error = $"Amount requires approval (threshold {SecurityPolicy.LargeAmountApprovalThreshold:C}). Request {id} submitted.";
                return false;
            }

            try
            {
                using (var conn = new SqliteConnection(GetConnectionString()))
                {
                    conn.Open();
                    using (var tx = conn.BeginTransaction())
                    {
                        var account = LockAccount(conn, tx, accountNumber);
                        if (!ValidateActiveAccountSnapshot(account, out error))
                        {
                            tx.Rollback();
                            return false;
                        }

                        if (amount > account.Balance)
                        {
                            error = "Insufficient balance for this withdrawal.";
                            tx.Rollback();
                            return false;
                        }

                        UpdateBalance(conn, tx, accountNumber, -amount);
                        var tid = InsertTransactionRecordReturningId(conn, tx, accountNumber, account.FullName, "Withdraw", amount, handledBy);
                        PostLedgerPair(conn, tx, tid, accountNumber, "CASH", amount, "Withdraw " + tid, handledBy);
                        tx.Commit();
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                error = "Withdrawal could not be completed. Please try again.";
                LogDbError("ProcessWithdraw", null, ex);
                return false;
            }
        }

        public static bool ProcessTransfer(string sourceAccount, string destinationAccount, decimal amount, string handledBy, out string error)
            => ProcessTransferCore(sourceAccount, destinationAccount, amount, handledBy, skipApproval: false, out error);

        internal static bool ProcessTransferCore(string sourceAccount, string destinationAccount, decimal amount, string handledBy, bool skipApproval, out string error)
        {
            error = null;
            sourceAccount = sourceAccount?.Trim();
            destinationAccount = destinationAccount?.Trim();
            handledBy = GetTransactionActor(handledBy);

            if (!ValidateTransactionAmount(amount, out error))
                return false;
            if (string.IsNullOrEmpty(sourceAccount) || string.IsNullOrEmpty(destinationAccount))
            {
                error = "Please select valid source and destination accounts.";
                return false;
            }
            if (string.Equals(sourceAccount, destinationAccount, StringComparison.OrdinalIgnoreCase))
            {
                error = "Source and destination accounts must be different.";
                return false;
            }

            if (!skipApproval && RequiresApproval(amount))
            {
                var id = CreateApprovalRequest("Transfer", sourceAccount, destinationAccount, amount, handledBy);
                error = $"Amount requires approval (threshold {SecurityPolicy.LargeAmountApprovalThreshold:C}). Request {id} submitted.";
                return false;
            }

            try
            {
                using (var conn = new SqliteConnection(GetConnectionString()))
                {
                    conn.Open();
                    using (var tx = conn.BeginTransaction())
                    {
                        var first = string.Compare(sourceAccount, destinationAccount, StringComparison.Ordinal) <= 0
                            ? sourceAccount : destinationAccount;
                        var second = first == sourceAccount ? destinationAccount : sourceAccount;

                        var accountOne = LockAccount(conn, tx, first);
                        var accountTwo = LockAccount(conn, tx, second);
                        var source = string.Equals(first, sourceAccount, StringComparison.OrdinalIgnoreCase) ? accountOne : accountTwo;
                        var destination = string.Equals(first, destinationAccount, StringComparison.OrdinalIgnoreCase) ? accountOne : accountTwo;

                        if (!ValidateActiveAccountSnapshot(source, out error) || !ValidateActiveAccountSnapshot(destination, out error))
                        {
                            tx.Rollback();
                            if (error == null) error = "One or both accounts could not be found.";
                            return false;
                        }

                        if (amount > source.Balance)
                        {
                            error = "Insufficient balance for this transfer.";
                            tx.Rollback();
                            return false;
                        }

                        UpdateBalance(conn, tx, source.AccountNumber, -amount);
                        UpdateBalance(conn, tx, destination.AccountNumber, amount);
                        var tidOut = InsertTransactionRecordReturningId(conn, tx, source.AccountNumber, source.FullName, "Transfer", amount, handledBy, destination.AccountNumber, "Out");
                        InsertTransactionRecordReturningId(conn, tx, destination.AccountNumber, destination.FullName, "Transfer", amount, handledBy, source.AccountNumber, "In");
                        PostLedgerPair(conn, tx, tidOut, source.AccountNumber, destination.AccountNumber, amount, "Transfer " + tidOut, handledBy);
                        tx.Commit();
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                error = "Transfer could not be completed. Please try again.";
                LogDbError("ProcessTransfer", null, ex);
                return false;
            }
        }

        private sealed class AccountSnapshot
        {
            public string AccountNumber { get; set; }
            public string FullName { get; set; }
            public decimal Balance { get; set; }
            public string Status { get; set; }
        }

        private static bool ValidateTransactionAmount(decimal amount, out string error)
        {
            error = null;
            if (amount <= 0)
            {
                error = "Amount must be greater than zero.";
                return false;
            }
            return true;
        }

        private static bool ValidateActiveAccount(DataRow account, out string error)
        {
            error = null;
            if (account == null)
            {
                error = "Account not found. Please select a valid account.";
                return false;
            }
            return ValidateActiveAccountSnapshot(new AccountSnapshot
            {
                AccountNumber = account["AccountNumber"]?.ToString(),
                FullName = account["FullName"]?.ToString(),
                Balance = account.Table.Columns.Contains("Balance") && account["Balance"] != DBNull.Value
                    ? Convert.ToDecimal(account["Balance"]) : 0,
                Status = account["Status"]?.ToString()
            }, out error);
        }

        private static bool ValidateActiveAccountSnapshot(AccountSnapshot account, out string error)
        {
            error = null;
            if (account == null || string.IsNullOrWhiteSpace(account.AccountNumber))
            {
                error = "Account not found. Please select a valid account.";
                return false;
            }
            if (!string.Equals(account.Status ?? "", "Active", StringComparison.OrdinalIgnoreCase))
            {
                error = "This account is not active.";
                return false;
            }
            return true;
        }

        private static AccountSnapshot LockAccount(SqliteConnection conn, SqliteTransaction tx, string accountNumber)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "SELECT AccountNumber, FullName, Balance, Status FROM Accounts WHERE AccountNumber=@n";
                cmd.Parameters.AddWithValue("@n", accountNumber);
                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) return null;
                    return new AccountSnapshot
                    {
                        AccountNumber = reader["AccountNumber"]?.ToString(),
                        FullName = reader["FullName"]?.ToString(),
                        Balance = Convert.ToDecimal(reader["Balance"]),
                        Status = reader["Status"]?.ToString()
                    };
                }
            }
        }

        private static void UpdateBalance(SqliteConnection conn, SqliteTransaction tx, string accountNumber, decimal delta)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "UPDATE Accounts SET Balance=Balance+@d WHERE AccountNumber=@n";
                cmd.Parameters.AddWithValue("@d", delta);
                cmd.Parameters.AddWithValue("@n", accountNumber);
                cmd.ExecuteNonQuery();
            }
        }

        private static void InsertTransactionRecord(
            SqliteConnection conn,
            SqliteTransaction tx,
            string accountNumber,
            string customerName,
            string type,
            decimal amount,
            string handledBy,
            string relatedAccountNumber = null,
            string transferDirection = null,
            string status = "Completed")
        {
            var tid = GenerateTransactionId(conn, tx);
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText =
                    "INSERT INTO Transactions (TransactionId, AccountNumber, CustomerName, Type, Amount, Status, HandledBy, RelatedAccountNumber, TransferDirection, CreatedAt) " +
                    "VALUES (@tid, @acct, @cust, @type, @amt, @status, @by, @related, @dir, GETDATE())";
                cmd.Parameters.AddWithValue("@tid", tid);
                cmd.Parameters.AddWithValue("@acct", accountNumber);
                cmd.Parameters.AddWithValue("@cust", customerName);
                cmd.Parameters.AddWithValue("@type", type);
                cmd.Parameters.AddWithValue("@amt", amount);
                cmd.Parameters.AddWithValue("@status", status);
                cmd.Parameters.AddWithValue("@by", handledBy);
                cmd.Parameters.AddWithValue("@related", (object)relatedAccountNumber ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@dir", (object)transferDirection ?? DBNull.Value);
                cmd.ExecuteNonQuery();
            }
        }

        private static string GenerateTransactionId(SqliteConnection conn, SqliteTransaction tx)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "SELECT COUNT(1) FROM Transactions";
                var count = Convert.ToInt32(cmd.ExecuteScalar());
                return $"TXN-{10000 + count + 1}";
            }
        }

        private static string GenerateTransactionId()
        {
            var next = ScalarInt("SELECT COUNT(1) FROM Transactions") + 1;
            return $"TXN-{10000 + next}";
        }

        public static string FormatTransactionId(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "-";
            if (raw.StartsWith("TXN-", StringComparison.OrdinalIgnoreCase)) return raw;
            if (raw.Length == 14 && long.TryParse(raw, out _))
                return "TXN-" + raw.Substring(8);
            if (int.TryParse(raw, out var n))
                return $"TXN-{10000 + n}";
            return "TXN-" + raw;
        }

        public static DataTable Query(string sql, params SqliteParameter[] parameters)
        {
            sql = SqlDialect.ToSqlite(sql);
            var dt = new DataTable();
            using (var conn = new SqliteConnection(GetConnectionString()))
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = sql;
                try
                {
                    if (parameters != null)
                    {
                        foreach (var p in parameters)
                            cmd.Parameters.Add(new SqliteParameter(p.ParameterName, p.Value ?? DBNull.Value));
                    }
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                        dt.Load(reader);
                }
                catch (Exception ex)
                {
                    LogDbError(sql, parameters, ex);
                    throw;
                }
            }
            return dt;
        }

        public static int Execute(string sql, params SqliteParameter[] parameters)
        {
            if (IsSqlServerOnlyBatch(sql))
                return 0;

            sql = SqlDialect.ToSqlite(sql);
            using (var conn = new SqliteConnection(GetConnectionString()))
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = sql;
                try
                {
                    if (parameters != null)
                    {
                        foreach (var p in parameters)
                            cmd.Parameters.Add(new SqliteParameter(p.ParameterName, p.Value ?? DBNull.Value));
                    }
                    conn.Open();
                    var result = cmd.ExecuteNonQuery();
                    CloudDbSync.NotifyLocalChanged();
                    return result;
                }
                catch (Exception ex)
                {
                    LogDbError(sql, parameters, ex);
                    throw;
                }
            }
        }

        private static bool IsSqlServerOnlyBatch(string sql)
        {
            if (string.IsNullOrWhiteSpace(sql)) return false;
            return Regex.IsMatch(sql,
                @"\bIF\s+OBJECT_ID\b|\bIF\s+COL_LENGTH\b|\bIF\s+EXISTS\s*\(\s*SELECT\s+1\s+FROM\s+sys\.|\bBACKUP\s+DATABASE\b|\bRESTORE\s+DATABASE\b|\bALTER\s+DATABASE\b",
                RegexOptions.IgnoreCase);
        }

        public static int GetEmployeeCount() => ScalarInt("SELECT COUNT(1) FROM Users WHERE Role='Employee' AND ISNULL(IsDisabled,0)=0");

        public static decimal GetTotalDeposits() =>
            ScalarDecimal("SELECT COALESCE(SUM(Amount),0) FROM Transactions WHERE Type='Deposit'");

        public static decimal GetTotalWithdrawals() =>
            ScalarDecimal("SELECT COALESCE(SUM(Amount),0) FROM Transactions WHERE Type='Withdraw'");

        public static decimal GetTotalTransfers() =>
            ScalarDecimal("SELECT COALESCE(SUM(Amount),0) FROM Transactions WHERE Type='Transfer' AND (TransferDirection IS NULL OR TransferDirection='Out')");

        public static decimal GetTotalLoanExposure()
        {
            var fromLoans = ScalarDecimal(
                "SELECT COALESCE(SUM(RemainingBalance),0) FROM Loans WHERE Status IN ('Active','Overdue','Pending')");
            if (fromLoans > 0)
                return fromLoans;
            return ScalarDecimal("SELECT COALESCE(SUM(Balance * 0.5),0) FROM Accounts WHERE Status='Active'");
        }

        public static DataTable GetAllLoans()
        {
            return Query(@"
SELECT LoanId, ClientName, AccountNumber, LoanAmount, PaidAmount, RemainingBalance, Status, DueDate, Guarantor, Collateral
FROM Loans
ORDER BY DueDate ASC, ClientName");
        }

        public static string FormatGuarantorCollateral(object guarantor, object collateral)
        {
            var parts = new List<string>();
            var g = guarantor?.ToString()?.Trim();
            var c = collateral?.ToString()?.Trim();
            if (!string.IsNullOrEmpty(g)) parts.Add("Guarantor: " + g);
            if (!string.IsNullOrEmpty(c)) parts.Add("Collateral: " + c);
            return parts.Count > 0 ? string.Join(" | ", parts) : "-";
        }

        public static string GenerateNewLoanId()
        {
            var dt = Query("SELECT COUNT(1) FROM Loans");
            var n = dt.Rows.Count > 0 ? Convert.ToInt32(dt.Rows[0][0]) : 0;
            return "LN-" + (10000 + n + 1);
        }

        public static bool CreateLoan(
            string clientName,
            string accountNumber,
            decimal loanAmount,
            string guarantor,
            string collateral,
            DateTime dueDate,
            string status,
            out string error)
        {
            error = null;
            clientName = clientName?.Trim();
            accountNumber = accountNumber?.Trim();
            guarantor = string.IsNullOrWhiteSpace(guarantor) ? null : guarantor.Trim();
            collateral = string.IsNullOrWhiteSpace(collateral) ? null : collateral.Trim();
            status = string.IsNullOrWhiteSpace(status) ? "Active" : status.Trim();

            if (string.IsNullOrWhiteSpace(clientName) || string.IsNullOrWhiteSpace(accountNumber))
            {
                error = "Client name and account number are required.";
                return false;
            }
            if (loanAmount <= 0)
            {
                error = "Loan amount must be greater than zero.";
                return false;
            }

            var acct = Query(
                "SELECT FullName FROM Accounts WHERE AccountNumber=@a LIMIT 1",
                new SqliteParameter("@a", accountNumber));
            if (acct.Rows.Count == 0)
            {
                error = "Account number was not found.";
                return false;
            }

            var loanId = GenerateNewLoanId();
            try
            {
                Execute(
                    "INSERT INTO Loans (LoanId, ClientName, AccountNumber, LoanAmount, PaidAmount, RemainingBalance, Status, DueDate, Guarantor, Collateral) " +
                    "VALUES (@id, @client, @acct, @amt, 0, @amt, @status, @due, @guar, @coll)",
                    new SqliteParameter("@id", loanId),
                    new SqliteParameter("@client", clientName),
                    new SqliteParameter("@acct", accountNumber),
                    new SqliteParameter("@amt", loanAmount),
                    new SqliteParameter("@status", status),
                    new SqliteParameter("@due", dueDate.ToString("yyyy-MM-dd")),
                    new SqliteParameter("@guar", (object)guarantor ?? DBNull.Value),
                    new SqliteParameter("@coll", (object)collateral ?? DBNull.Value));

                // Credit the client account with the loan proceeds.
                ProcessDepositImmediate(accountNumber, loanAmount, GetTransactionActor(), out _);
                LogAudit("Loans", "Create", Session.Username ?? "admin",
                    $"Loan {loanId} for {clientName} ({accountNumber}) amount {loanAmount:C}; guarantor={guarantor ?? "-"}");
                CloudDbSync.NotifyLocalChanged();
                return true;
            }
            catch (Exception ex)
            {
                error = "Could not create loan: " + ex.Message;
                LogDbError("CreateLoan", null, ex);
                return false;
            }
        }

        public static bool UpdateLoan(
            string loanId,
            string clientName,
            string accountNumber,
            decimal loanAmount,
            decimal paidAmount,
            string guarantor,
            string collateral,
            DateTime dueDate,
            string status,
            out string error)
        {
            error = null;
            loanId = loanId?.Trim();
            if (string.IsNullOrWhiteSpace(loanId))
            {
                error = "Loan ID is required.";
                return false;
            }
            if (loanAmount < 0 || paidAmount < 0)
            {
                error = "Amounts cannot be negative.";
                return false;
            }
            var remaining = Math.Max(0, loanAmount - paidAmount);
            if (string.IsNullOrWhiteSpace(status))
                status = remaining <= 0 ? "Paid" : "Active";

            var rows = Execute(
                "UPDATE Loans SET ClientName=@client, AccountNumber=@acct, LoanAmount=@amt, PaidAmount=@paid, " +
                "RemainingBalance=@rem, Status=@status, DueDate=@due, Guarantor=@guar, Collateral=@coll WHERE LoanId=@id",
                new SqliteParameter("@client", clientName?.Trim() ?? ""),
                new SqliteParameter("@acct", accountNumber?.Trim() ?? ""),
                new SqliteParameter("@amt", loanAmount),
                new SqliteParameter("@paid", paidAmount),
                new SqliteParameter("@rem", remaining),
                new SqliteParameter("@status", status.Trim()),
                new SqliteParameter("@due", dueDate.ToString("yyyy-MM-dd")),
                new SqliteParameter("@guar", string.IsNullOrWhiteSpace(guarantor) ? (object)DBNull.Value : guarantor.Trim()),
                new SqliteParameter("@coll", string.IsNullOrWhiteSpace(collateral) ? (object)DBNull.Value : collateral.Trim()),
                new SqliteParameter("@id", loanId));

            if (rows == 0)
            {
                error = "Loan not found.";
                return false;
            }
            LogAudit("Loans", "Update", Session.Username ?? "admin", "Updated loan " + loanId);
            CloudDbSync.NotifyLocalChanged();
            return true;
        }

        public static bool DeleteLoan(string loanId, out string error)
        {
            error = null;
            loanId = loanId?.Trim();
            if (string.IsNullOrWhiteSpace(loanId))
            {
                error = "Loan ID is required.";
                return false;
            }
            var rows = Execute("DELETE FROM Loans WHERE LoanId=@id", new SqliteParameter("@id", loanId));
            if (rows == 0)
            {
                error = "Loan not found.";
                return false;
            }
            LogAudit("Loans", "Delete", Session.Username ?? "admin", "Deleted loan " + loanId);
            CloudDbSync.NotifyLocalChanged();
            return true;
        }

        public static DataRow GetLoanById(string loanId)
        {
            var dt = Query(
                "SELECT * FROM Loans WHERE LoanId=@id LIMIT 1",
                new SqliteParameter("@id", loanId ?? ""));
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public static int GetTodayTransactionCount() =>
            ScalarInt("SELECT COUNT(1) FROM Transactions WHERE CAST(CreatedAt AS DATE)=CAST(GETDATE() AS DATE)");

        public static DataTable GetTodayTransactions()
        {
            return Query(
                "SELECT TransactionId, CustomerName, AccountNumber, Type, Amount, CreatedAt, Status, HandledBy " +
                "FROM Transactions WHERE CAST(CreatedAt AS DATE)=CAST(GETDATE() AS DATE) ORDER BY CreatedAt DESC");
        }

        public static DataRow GetPrimaryAccountForUser(string username)
        {
            var dt = Query(
                "SELECT TOP 1 AccountNumber, FullName, AccountType, Balance, Status, OwnerUserName FROM Accounts " +
                "WHERE OwnerUserName=@u ORDER BY AccountNumber",
                new SqliteParameter("@u", username ?? ""));
            if (dt.Rows.Count > 0) return dt.Rows[0];

            var user = GetUserByUsername(username);
            if (user == null) return null;

            dt = Query(
                "SELECT TOP 1 AccountNumber, FullName, AccountType, Balance, Status FROM Accounts WHERE FullName=@n ORDER BY AccountNumber",
                new SqliteParameter("@n", user["FullName"]?.ToString() ?? ""));
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public static int GetUserCount() => ScalarInt("SELECT COUNT(1) FROM Users");
        public static int GetAccountCount() => ScalarInt("SELECT COUNT(1) FROM Accounts");
        public static int GetTransactionCount() => ScalarInt("SELECT COUNT(1) FROM Transactions");
        public static decimal GetTotalBalance() => ScalarDecimal("SELECT COALESCE(SUM(Balance),0) FROM Accounts");

        public static decimal GetBalanceByAccountType(string accountType)
        {
            var type = AccountTypeHelper.Normalize(accountType);
            var dt = Query(
                "SELECT COALESCE(SUM(Balance),0) FROM Accounts WHERE AccountType=@t",
                new SqliteParameter("@t", type));
            return dt.Rows.Count > 0 && decimal.TryParse(dt.Rows[0][0].ToString(), out var v) ? v : 0m;
        }

        public static int GetAccountCountByType(string accountType)
        {
            var type = AccountTypeHelper.Normalize(accountType);
            var dt = Query(
                "SELECT COUNT(1) FROM Accounts WHERE AccountType=@t",
                new SqliteParameter("@t", type));
            return dt.Rows.Count > 0 && int.TryParse(dt.Rows[0][0].ToString(), out var v) ? v : 0;
        }

        public static DataTable GetBankMoneyDistribution()
        {
            return Query(@"
SELECT
    COALESCE(SUM(CASE WHEN AccountType = 'Savings' THEN Balance ELSE 0 END), 0) AS SavingsBalance,
    COALESCE(SUM(CASE WHEN AccountType = 'Current' THEN Balance ELSE 0 END), 0) AS CurrentBalance,
    COALESCE(SUM(Balance), 0) AS TotalHeld,
    COALESCE(SUM(CASE WHEN AccountType = 'Savings' THEN 1 ELSE 0 END), 0) AS SavingsAccounts,
    COALESCE(SUM(CASE WHEN AccountType = 'Current' THEN 1 ELSE 0 END), 0) AS CurrentAccounts,
    COUNT(1) AS TotalAccounts
FROM Accounts");
        }

        public static int GetActiveAccountCount() => ScalarInt("SELECT COUNT(1) FROM Accounts WHERE Status='Active'");
        public static int GetCustomersServedToday() => ScalarInt("SELECT COUNT(DISTINCT CustomerName) FROM Transactions WHERE CAST(CreatedAt AS DATE)=CAST(GETDATE() AS DATE)");
        public static decimal GetTodayDeposits() => ScalarDecimal("SELECT COALESCE(SUM(Amount),0) FROM Transactions WHERE Type='Deposit' AND CAST(CreatedAt AS DATE)=CAST(GETDATE() AS DATE)");
        public static decimal GetTodayWithdrawals() => ScalarDecimal("SELECT COALESCE(SUM(Amount),0) FROM Transactions WHERE Type='Withdraw' AND CAST(CreatedAt AS DATE)=CAST(GETDATE() AS DATE)");

        private static int ScalarInt(string sql)
        {
            var dt = Query(sql);
            return dt.Rows.Count > 0 && int.TryParse(dt.Rows[0][0].ToString(), out int v) ? v : 0;
        }

        private static decimal ScalarDecimal(string sql)
        {
            var dt = Query(sql);
            return dt.Rows.Count > 0 && decimal.TryParse(dt.Rows[0][0].ToString(), out decimal v) ? v : 0;
        }

        public static DataTable GetRecentTransactions(int limit = 20)
        {
            return Query($"SELECT TOP {limit} TransactionId, CustomerName, AccountNumber, Type, Amount, CreatedAt, Status, HandledBy, RelatedAccountNumber, TransferDirection FROM Transactions ORDER BY CreatedAt DESC");
        }

        public static DataTable GetAllTransactions()
        {
            return Query("SELECT TransactionId, CustomerName, AccountNumber, Type, Amount, CreatedAt, Status, HandledBy, RelatedAccountNumber, TransferDirection FROM Transactions ORDER BY CreatedAt DESC");
        }

        public static DataTable GetEmployeeTransactions(
            string username,
            string fullName,
            DateTime? onDate,
            string typeFilter,
            string searchTerm,
            int limit = 500)
        {
            var sql = new StringBuilder();
            sql.Append($"SELECT TOP {limit} TransactionId, CustomerName, AccountNumber, Type, Amount, CreatedAt, Status, HandledBy, RelatedAccountNumber, TransferDirection ");
            sql.Append("FROM Transactions WHERE (");
            sql.Append("LTRIM(RTRIM(HandledBy)) = LTRIM(RTRIM(@user)) OR ");
            sql.Append("LTRIM(RTRIM(HandledBy)) = LTRIM(RTRIM(@name)) OR ");
            sql.Append("(LTRIM(RTRIM(@user)) = 'employee' AND LTRIM(RTRIM(HandledBy)) IN ('Employee01', 'Employee User'))");
            sql.Append(") ");

            var parms = new List<SqliteParameter>
            {
                new SqliteParameter("@user", username ?? string.Empty),
                new SqliteParameter("@name", fullName ?? string.Empty)
            };

            if (onDate.HasValue)
            {
                sql.Append("AND CAST(CreatedAt AS DATE) = @day ");
                parms.Add(new SqliteParameter("@day", onDate.Value.Date));
            }

            if (!string.IsNullOrWhiteSpace(typeFilter))
            {
                sql.Append("AND LTRIM(RTRIM(Type)) = @type ");
                parms.Add(new SqliteParameter("@type", typeFilter.Trim()));
            }

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                sql.Append("AND (CustomerName LIKE @q OR AccountNumber LIKE @q OR HandledBy LIKE @q OR TransactionId LIKE @q) ");
                parms.Add(new SqliteParameter("@q", "%" + searchTerm.Trim() + "%"));
            }

            sql.Append("ORDER BY CreatedAt DESC");
            return Query(sql.ToString(), parms.ToArray());
        }

        public static DataTable GetAllAccounts()
        {
            return Query("SELECT Id, FullName, AccountNumber, AccountType, Balance, Status FROM Accounts ORDER BY FullName");
        }

        public static DataTable GetClientLoans(string username)
        {
            return Query(@"
SELECT LoanId, ClientName, AccountNumber, LoanAmount, PaidAmount, RemainingBalance, Status, DueDate, Guarantor, Collateral
FROM Loans l
INNER JOIN Users u ON u.FullName = l.ClientName
WHERE u.UserName=@u AND u.Role='Client'
ORDER BY DueDate ASC",
                new SqliteParameter("@u", username ?? ""));
        }

        public static decimal GetClientTodayDeposits(string username)
        {
            var dt = Query(@"
SELECT COALESCE(SUM(t.Amount),0)
FROM Transactions t
INNER JOIN Accounts a ON a.AccountNumber = t.AccountNumber
WHERE t.Type = 'Deposit'
  AND date(t.CreatedAt) = date('now','localtime')
  AND (
        a.OwnerUserName = @u
        OR EXISTS (
            SELECT 1 FROM Users u
            WHERE u.UserName = @u AND u.Role = 'Client' AND u.FullName = a.FullName
        )
      )",
                new SqliteParameter("@u", username ?? ""));
            return dt.Rows.Count > 0 && decimal.TryParse(dt.Rows[0][0].ToString(), out var v) ? v : 0;
        }

        public static decimal GetClientTodayWithdrawals(string username)
        {
            var dt = Query(@"
SELECT COALESCE(SUM(t.Amount),0)
FROM Transactions t
INNER JOIN Accounts a ON a.AccountNumber = t.AccountNumber
WHERE t.Type = 'Withdraw'
  AND date(t.CreatedAt) = date('now','localtime')
  AND (
        a.OwnerUserName = @u
        OR EXISTS (
            SELECT 1 FROM Users u
            WHERE u.UserName = @u AND u.Role = 'Client' AND u.FullName = a.FullName
        )
      )",
                new SqliteParameter("@u", username ?? ""));
            return dt.Rows.Count > 0 && decimal.TryParse(dt.Rows[0][0].ToString(), out var v) ? v : 0;
        }

        public static DataTable GetClientAccounts(string username)
        {
            return Query(
                "SELECT a.AccountNumber, a.AccountType, a.Balance, a.Status, COALESCE(u.FullName, a.FullName) AS FullName " +
                "FROM Accounts a " +
                "LEFT JOIN Users u ON u.UserName = a.OwnerUserName " +
                "WHERE a.OwnerUserName=@user " +
                "   OR (a.OwnerUserName IS NULL AND EXISTS (" +
                "         SELECT 1 FROM Users ux WHERE ux.UserName=@user AND ux.Role='Client' AND ux.FullName=a.FullName)) " +
                "ORDER BY a.AccountNumber",
                new SqliteParameter("@user", username ?? ""));
        }

        public static DataTable GetClientRecentTransactions(string username, int limit = 2)
        {
            return Query(
                "SELECT TOP " + limit + " " +
                "    t.TransactionId, t.CustomerName, t.AccountNumber, t.Type, t.Amount, t.CreatedAt, t.Status, t.HandledBy, t.RelatedAccountNumber, t.TransferDirection " +
                "FROM Transactions t " +
                "INNER JOIN Accounts a ON a.AccountNumber = t.AccountNumber " +
                "WHERE a.OwnerUserName=@user " +
                "   OR (a.OwnerUserName IS NULL AND EXISTS (" +
                "         SELECT 1 FROM Users u WHERE u.UserName=@user AND u.Role='Client' AND u.FullName=a.FullName)) " +
                "ORDER BY t.CreatedAt DESC",
                new SqliteParameter("@user", username ?? ""));
        }

        public static DataTable GetClientTransactions(string username)
        {
            return Query(
                "SELECT " +
                "    t.TransactionId, t.CustomerName, t.AccountNumber, t.Type, t.Amount, t.CreatedAt, t.Status, t.HandledBy, t.RelatedAccountNumber, t.TransferDirection " +
                "FROM Transactions t " +
                "INNER JOIN Accounts a ON a.AccountNumber = t.AccountNumber " +
                "WHERE a.OwnerUserName=@user " +
                "   OR (a.OwnerUserName IS NULL AND EXISTS (" +
                "         SELECT 1 FROM Users u WHERE u.UserName=@user AND u.Role='Client' AND u.FullName=a.FullName)) " +
                "ORDER BY t.CreatedAt DESC",
                new SqliteParameter("@user", username ?? ""));
        }

        public static string[] GetClientUserDisplayOptions()
        {
            var options = new List<string>();
            foreach (DataRow row in Query("SELECT UserName, FullName FROM Users WHERE Role='Client' ORDER BY FullName, UserName").Rows)
            {
                var username = row["UserName"]?.ToString()?.Trim();
                var fullName = row["FullName"]?.ToString()?.Trim();
                if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(fullName))
                    continue;
                options.Add($"{username} - {fullName}");
            }
            return options.ToArray();
        }

        public static string[] GetStaffPasswordChangeOptions(string excludeUsername = null)
        {
            var options = new List<string>();
            foreach (DataRow row in Query(
                "SELECT UserName, FullName, Role FROM Users WHERE Role IN ('Client','Employee') AND ISNULL(IsDisabled,0)=0 ORDER BY Role, FullName, UserName").Rows)
            {
                var username = row["UserName"]?.ToString()?.Trim();
                var fullName = row["FullName"]?.ToString()?.Trim();
                var role = row["Role"]?.ToString()?.Trim();
                if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(fullName))
                    continue;
                if (!string.IsNullOrEmpty(excludeUsername) &&
                    string.Equals(username, excludeUsername, StringComparison.OrdinalIgnoreCase))
                    continue;
                options.Add($"{username} - {fullName} ({role})");
            }
            return options.ToArray();
        }

        public static bool TryParseStaffPasswordOption(string display, out string username, out string fullName, out string role)
        {
            username = null;
            fullName = null;
            role = null;
            if (string.IsNullOrWhiteSpace(display))
                return false;

            var roleStart = display.LastIndexOf('(');
            var roleEnd = display.LastIndexOf(')');
            if (roleStart < 0 || roleEnd <= roleStart)
                return TryParseClientUserDisplay(display, out username, out fullName);

            role = display.Substring(roleStart + 1, roleEnd - roleStart - 1).Trim();
            var userPart = display.Substring(0, roleStart).Trim();
            return TryParseClientUserDisplay(userPart, out username, out fullName);
        }

        public static bool TryParseClientUserDisplay(string display, out string username, out string fullName)
        {
            username = null;
            fullName = null;
            if (string.IsNullOrWhiteSpace(display))
                return false;

            var parts = display.Split(new[] { " - " }, 2, StringSplitOptions.None);
            if (parts.Length != 2)
                return false;

            username = parts[0].Trim();
            fullName = parts[1].Trim();
            return !string.IsNullOrEmpty(username) && !string.IsNullOrEmpty(fullName);
        }

        public static string OpenAdditionalAccount(string fullName, string accountType, out string error)
        {
            error = null;
            fullName = fullName?.Trim();
            accountType = AccountTypeHelper.Normalize(accountType);
            if (string.IsNullOrEmpty(fullName))
            {
                error = "Please select a client.";
                return null;
            }

            var user = GetClientUserByFullName(fullName);
            if (user == null)
            {
                error = "This client does not exist.";
                return null;
            }

            var accountNumber = GenerateUniqueAccountNumber();
            Execute(
                "INSERT INTO Accounts (FullName, AccountNumber, AccountType, Balance, Status, OwnerUserName) VALUES (@n, @a, @t, 0, 'Active', @owner)",
                new SqliteParameter("@n", fullName),
                new SqliteParameter("@a", accountNumber),
                new SqliteParameter("@t", accountType),
                new SqliteParameter("@owner", user["UserName"]?.ToString() ?? (object)DBNull.Value));

            return accountNumber;
        }

        public static DataRow GetClientUserByFullName(string fullName)
        {
            var dt = Query(
                "SELECT TOP 1 * FROM Users WHERE FullName=@n AND Role='Client'",
                new SqliteParameter("@n", fullName));
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public static DataTable GetAllUsers()
        {
            return GetAllUsersExtended();
        }

        public static DataTable GetAllUsersExtended()
        {
            return Query("SELECT UserName, FullName, Role, ISNULL(IsDisabled,0) AS IsDisabled, CreatedAt FROM Users ORDER BY FullName");
        }

        public static bool IsUserDisabled(string username)
        {
            var dt = Query(
                "SELECT ISNULL(IsDisabled,0) FROM Users WHERE UserName=@u",
                new SqliteParameter("@u", username));
            return dt.Rows.Count > 0 && Convert.ToBoolean(dt.Rows[0][0]);
        }

        public static UserPermissionSet GetUserPermissions(string username)
        {
            var dt = Query("SELECT * FROM UserPermissions WHERE UserName=@u", new SqliteParameter("@u", username));
            if (dt.Rows.Count > 0)
                return UserPermissionSet.FromRow(dt.Rows[0]);

            var user = GetUserByUsername(username);
            var role = user?["Role"]?.ToString() ?? "";
            if (role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                return UserPermissionSet.AdminAll();
            if (role.Equals("Employee", StringComparison.OrdinalIgnoreCase))
                return UserPermissionSet.EmployeeDefaults();
            return UserPermissionSet.ClientDefaults();
        }

        public static string GetPermissionSummary(string username)
        {
            return GetUserPermissions(username).ToSummary();
        }

        public static void SaveUserPermissions(string username, UserPermissionSet permissions)
        {
            if (string.IsNullOrWhiteSpace(username) || permissions == null)
                return;

            var exists = Query(
                "SELECT COUNT(1) FROM UserPermissions WHERE UserName=@u",
                new SqliteParameter("@u", username));
            var hasRow = exists.Rows.Count > 0 && Convert.ToInt32(exists.Rows[0][0]) > 0;

            if (hasRow)
            {
                Execute(
                    "UPDATE UserPermissions SET Finance=@f, Loans=@l, Deposits=@d, Withdrawals=@w, Transfers=@t, Reports=@r, UserManagement=@m WHERE UserName=@u",
                    new SqliteParameter("@u", username),
                    new SqliteParameter("@f", permissions.Finance ? 1 : 0),
                    new SqliteParameter("@l", permissions.Loans ? 1 : 0),
                    new SqliteParameter("@d", permissions.Deposits ? 1 : 0),
                    new SqliteParameter("@w", permissions.Withdrawals ? 1 : 0),
                    new SqliteParameter("@t", permissions.Transfers ? 1 : 0),
                    new SqliteParameter("@r", permissions.Reports ? 1 : 0),
                    new SqliteParameter("@m", permissions.UserManagement ? 1 : 0));
            }
            else
            {
                Execute(
                    "INSERT INTO UserPermissions (UserName, Finance, Loans, Deposits, Withdrawals, Transfers, Reports, UserManagement) VALUES (@u, @f, @l, @d, @w, @t, @r, @m)",
                    new SqliteParameter("@u", username),
                    new SqliteParameter("@f", permissions.Finance ? 1 : 0),
                    new SqliteParameter("@l", permissions.Loans ? 1 : 0),
                    new SqliteParameter("@d", permissions.Deposits ? 1 : 0),
                    new SqliteParameter("@w", permissions.Withdrawals ? 1 : 0),
                    new SqliteParameter("@t", permissions.Transfers ? 1 : 0),
                    new SqliteParameter("@r", permissions.Reports ? 1 : 0),
                    new SqliteParameter("@m", permissions.UserManagement ? 1 : 0));
            }
        }

        public static bool SetPasswordByAdmin(string username, string newPassword, out string error)
        {
            error = null;
            username = username?.Trim();
            newPassword = newPassword?.Trim();

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(newPassword))
            {
                error = "Username and new password are required.";
                return false;
            }

            if (!SecurityPolicy.TryValidateNewPassword(newPassword, out error))
                return false;

            if (!UserExists(username))
            {
                error = "User not found.";
                return false;
            }

            var rows = Execute(
                "UPDATE Users SET PasswordHash=@p WHERE UserName=@u",
                new SqliteParameter("@p", PasswordHasher.Hash(newPassword)),
                new SqliteParameter("@u", username));

            if (rows == 0)
            {
                error = "Unable to update password.";
                return false;
            }

            LogAudit("Security", "AdminPasswordReset", username, $"Password reset by {GetTransactionActor()}");
            return true;
        }

        public static bool ChangePasswordByAdmin(string username, string currentPassword, string newPassword, out string error)
        {
            error = null;
            username = username?.Trim();
            currentPassword = currentPassword?.Trim();
            newPassword = newPassword?.Trim();

            if (string.IsNullOrEmpty(username))
            {
                error = "Please select a valid user.";
                return false;
            }

            if (string.IsNullOrEmpty(currentPassword) || string.IsNullOrEmpty(newPassword))
            {
                error = "Please fill in all password fields.";
                return false;
            }

            if (!SecurityPolicy.TryValidateNewPassword(newPassword, out error))
                return false;

            if (!UserExists(username))
            {
                error = "User not found.";
                return false;
            }

            if (!VerifyPassword(username, currentPassword))
            {
                error = "Current password is incorrect for this user.";
                return false;
            }

            if (string.Equals(currentPassword, newPassword, StringComparison.Ordinal))
            {
                error = "New password must be different from the current password.";
                return false;
            }

            var rows = Execute(
                "UPDATE Users SET PasswordHash=@p WHERE UserName=@u",
                new SqliteParameter("@p", PasswordHasher.Hash(newPassword)),
                new SqliteParameter("@u", username));

            if (rows == 0)
            {
                error = "Unable to update password. Please try again.";
                return false;
            }

            LogAudit("Security", "AdminPasswordChange", username, $"Password changed by {GetTransactionActor()}");
            return true;
        }

        public static bool UpdateUser(string username, string fullName, string role, out string error)
        {
            error = null;
            username = username?.Trim();
            fullName = fullName?.Trim();
            role = NormalizeRole(role);

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(fullName) || role == null)
            {
                error = "Please provide a valid full name and role.";
                return false;
            }

            if (!UserExists(username))
            {
                error = "User not found.";
                return false;
            }

            Execute(
                "UPDATE Users SET FullName=@n, Role=@r WHERE UserName=@u",
                new SqliteParameter("@n", fullName),
                new SqliteParameter("@r", role),
                new SqliteParameter("@u", username));
            return true;
        }

        public static bool SetUserDisabled(string username, bool disabled, out string error)
        {
            error = null;
            username = username?.Trim();
            if (string.IsNullOrEmpty(username))
            {
                error = "User not found.";
                return false;
            }

            if (!UserExists(username))
            {
                error = "User not found.";
                return false;
            }

            if (disabled)
            {
                var activeAdminsDt = Query(
                    "SELECT COUNT(1) FROM Users WHERE Role='Admin' AND ISNULL(IsDisabled,0)=0 AND UserName<>@u",
                    new SqliteParameter("@u", username));
                var activeAdmins = activeAdminsDt.Rows.Count > 0 ? Convert.ToInt32(activeAdminsDt.Rows[0][0]) : 0;
                var user = GetUserByUsername(username);
                if (user != null && user["Role"]?.ToString() == "Admin" && activeAdmins == 0)
                {
                    error = "Cannot disable the last active administrator.";
                    return false;
                }
            }

            Execute(
                "UPDATE Users SET IsDisabled=@d WHERE UserName=@u",
                new SqliteParameter("@d", disabled),
                new SqliteParameter("@u", username));
            return true;
        }

        public static string AdminCreateUser(string username, string password, string fullName, string role, string accountType, UserPermissionSet permissions, out string error)
        {
            error = null;
            username = username?.Trim();
            password = password?.Trim();
            fullName = fullName?.Trim();
            role = NormalizeRole(role);
            if (!string.IsNullOrWhiteSpace(accountType))
                accountType = AccountTypeHelper.Normalize(accountType);

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(fullName) || role == null)
            {
                error = "Please fill in all required fields.";
                return null;
            }

            if (!SecurityPolicy.TryValidateNewPassword(password, out error))
                return null;

            if (UserExists(username))
            {
                error = "This username is already taken.";
                return null;
            }

            Execute(
                "INSERT INTO Users (UserName, PasswordHash, Role, FullName, IsDisabled) VALUES (@u, @p, @r, @n, 0)",
                new SqliteParameter("@u", username),
                new SqliteParameter("@p", PasswordHasher.Hash(password)),
                new SqliteParameter("@r", role),
                new SqliteParameter("@n", fullName));

            var effectivePermissions = permissions ?? (role == "Admin"
                ? UserPermissionSet.AdminAll()
                : role == "Employee" ? UserPermissionSet.EmployeeDefaults() : UserPermissionSet.ClientDefaults());
            SaveUserPermissions(username, effectivePermissions);

            if (role != "Client" || string.IsNullOrWhiteSpace(accountType))
                return null;

            var accountNumber = GenerateUniqueAccountNumber();
            Execute(
                "INSERT INTO Accounts (FullName, AccountNumber, AccountType, Balance, Status, OwnerUserName) VALUES (@n, @a, @t, 0, 'Active', @owner)",
                new SqliteParameter("@n", fullName),
                new SqliteParameter("@a", accountNumber),
                new SqliteParameter("@t", accountType),
                new SqliteParameter("@owner", username));
            return accountNumber;
        }

        private static string NormalizeRole(string role)
        {
            if (string.IsNullOrWhiteSpace(role))
                return null;
            if (role.Equals("Admin", StringComparison.OrdinalIgnoreCase) || role.Equals("Administrator", StringComparison.OrdinalIgnoreCase))
                return "Admin";
            if (role.Equals("Employee", StringComparison.OrdinalIgnoreCase))
                return "Employee";
            if (role.Equals("Client", StringComparison.OrdinalIgnoreCase) || role.Equals("Customer", StringComparison.OrdinalIgnoreCase))
                return "Client";
            return null;
        }

        private static void EnsureUserPermissionSeeds()
        {
            foreach (DataRow row in Query("SELECT UserName, Role FROM Users").Rows)
            {
                var username = row["UserName"]?.ToString();
                if (string.IsNullOrEmpty(username))
                    continue;

                var exists = Query("SELECT COUNT(1) FROM UserPermissions WHERE UserName=@u", new SqliteParameter("@u", username));
                if (exists.Rows.Count > 0 && Convert.ToInt32(exists.Rows[0][0]) > 0)
                    continue;

                var role = row["Role"]?.ToString() ?? "";
                var perms = role == "Admin" ? UserPermissionSet.AdminAll()
                    : role == "Employee" ? UserPermissionSet.EmployeeDefaults()
                    : UserPermissionSet.ClientDefaults();
                SaveUserPermissions(username, perms);
            }
        }

        public static bool TestConnection(out string errorMessage)
        {
            errorMessage = null;
            try
            {
                using (var conn = new SqliteConnection(GetConnectionString()))
                {
                    conn.Open();
                    return true;
                }
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }

        public static bool TestConnection() => TestConnection(out _);

        public static int GetPendingTransactionCount()
        {
            return ScalarInt("SELECT COUNT(1) FROM Transactions WHERE Status='Pending'");
        }

        public static DateTime? GetLastTransactionTime()
        {
            var dt = Query("SELECT MAX(CreatedAt) FROM Transactions");
            if (dt.Rows.Count == 0 || dt.Rows[0][0] == DBNull.Value) return null;
            return Convert.ToDateTime(dt.Rows[0][0]);
        }
    }
}



