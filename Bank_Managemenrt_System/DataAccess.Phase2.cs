using System;
using System.Data;
using System.IO;
using Microsoft.Data.Sqlite;

namespace Bank_Managemenrt_System
{
    public static partial class DataAccess
    {
        private static void EnsurePhase2Schema()
        {
            Execute(@"
CREATE TABLE IF NOT EXISTS LedgerEntries (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    EntryId TEXT NOT NULL,
    TransactionId TEXT NOT NULL,
    AccountNumber TEXT NULL,
    EntryType TEXT NOT NULL,
    Amount REAL NOT NULL,
    Description TEXT NULL,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now','localtime')),
    CreatedBy TEXT NULL
)");
            Execute("CREATE INDEX IF NOT EXISTS IX_Ledger_TransactionId ON LedgerEntries (TransactionId)");
            Execute("CREATE INDEX IF NOT EXISTS IX_Ledger_AccountNumber ON LedgerEntries (AccountNumber)");

            Execute(@"
CREATE TABLE IF NOT EXISTS ApprovalRequests (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    RequestId TEXT NOT NULL UNIQUE,
    OperationType TEXT NOT NULL,
    AccountNumber TEXT NOT NULL,
    RelatedAccountNumber TEXT NULL,
    Amount REAL NOT NULL,
    RequestedBy TEXT NOT NULL,
    Status TEXT NOT NULL DEFAULT 'Pending',
    ReviewedBy TEXT NULL,
    ReviewNote TEXT NULL,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now','localtime')),
    ReviewedAt TEXT NULL
)");
            Execute("CREATE INDEX IF NOT EXISTS IX_Approvals_Status ON ApprovalRequests (Status, CreatedAt DESC)");
        }

        private static void UpgradePlaintextPasswordHashes()
        {
            try
            {
                var dt = Query("SELECT UserName, PasswordHash FROM Users");
                foreach (DataRow row in dt.Rows)
                {
                    var user = row["UserName"]?.ToString();
                    var stored = row["PasswordHash"]?.ToString() ?? "";
                    if (string.IsNullOrEmpty(user) || PasswordHasher.IsHashed(stored))
                        continue;

                    Execute(
                        "UPDATE Users SET PasswordHash=@p WHERE UserName=@u",
                        new SqliteParameter("@p", PasswordHasher.Hash(stored)),
                        new SqliteParameter("@u", user));
                }
            }
            catch (Exception ex)
            {
                LogDbError("UpgradePlaintextPasswordHashes", null, ex);
            }
        }

        private static void BackfillAccountOwners()
        {
            Execute(@"
UPDATE Accounts
SET OwnerUserName = (
    SELECT u.UserName FROM Users u
    WHERE u.FullName = Accounts.FullName AND u.Role = 'Client'
    LIMIT 1
)
WHERE OwnerUserName IS NULL
  AND EXISTS (
    SELECT 1 FROM Users u
    WHERE u.FullName = Accounts.FullName AND u.Role = 'Client'
)");
        }

        private static void PostLedgerPair(
            SqliteConnection conn,
            SqliteTransaction tx,
            string transactionId,
            string debitAccount,
            string creditAccount,
            decimal amount,
            string description,
            string createdBy)
        {
            var entryId = "LE-" + Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant();
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText =
                    "INSERT INTO LedgerEntries (EntryId, TransactionId, AccountNumber, EntryType, Amount, Description, CreatedAt, CreatedBy) " +
                    "VALUES (@e, @t, @acct, @type, @amt, @desc, datetime('now','localtime'), @by)";
                cmd.Parameters.AddWithValue("@e", entryId + "-D");
                cmd.Parameters.AddWithValue("@t", transactionId);
                cmd.Parameters.AddWithValue("@acct", (object)debitAccount ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@type", "Debit");
                cmd.Parameters.AddWithValue("@amt", amount);
                cmd.Parameters.AddWithValue("@desc", (object)description ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@by", (object)createdBy ?? DBNull.Value);
                cmd.ExecuteNonQuery();
            }

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText =
                    "INSERT INTO LedgerEntries (EntryId, TransactionId, AccountNumber, EntryType, Amount, Description, CreatedAt, CreatedBy) " +
                    "VALUES (@e, @t, @acct, @type, @amt, @desc, datetime('now','localtime'), @by)";
                cmd.Parameters.AddWithValue("@e", entryId + "-C");
                cmd.Parameters.AddWithValue("@t", transactionId);
                cmd.Parameters.AddWithValue("@acct", (object)creditAccount ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@type", "Credit");
                cmd.Parameters.AddWithValue("@amt", amount);
                cmd.Parameters.AddWithValue("@desc", (object)description ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@by", (object)createdBy ?? DBNull.Value);
                cmd.ExecuteNonQuery();
            }
        }

        private static string InsertTransactionRecordReturningId(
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
                    "VALUES (@tid, @acct, @cust, @type, @amt, @status, @by, @related, @dir, datetime('now','localtime'))";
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
            return tid;
        }

        public static bool RequiresApproval(decimal amount) =>
            amount >= SecurityPolicy.LargeAmountApprovalThreshold;

        public static string CreateApprovalRequest(
            string operationType,
            string accountNumber,
            string relatedAccountNumber,
            decimal amount,
            string requestedBy)
        {
            var requestId = "APR-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpperInvariant();
            Execute(
                "INSERT INTO ApprovalRequests (RequestId, OperationType, AccountNumber, RelatedAccountNumber, Amount, RequestedBy, Status, CreatedAt) " +
                "VALUES (@id, @op, @acct, @rel, @amt, @by, 'Pending', datetime('now','localtime'))",
                new SqliteParameter("@id", requestId),
                new SqliteParameter("@op", operationType),
                new SqliteParameter("@acct", accountNumber),
                new SqliteParameter("@rel", (object)relatedAccountNumber ?? DBNull.Value),
                new SqliteParameter("@amt", amount),
                new SqliteParameter("@by", requestedBy ?? "system"));
            LogAudit("Approvals", "Requested", requestedBy,
                $"{operationType} {amount:C} on {accountNumber} ({requestId})");
            return requestId;
        }

        public static DataTable GetPendingApprovals()
        {
            return Query(
                "SELECT RequestId, OperationType, AccountNumber, RelatedAccountNumber, Amount, RequestedBy, Status, CreatedAt " +
                "FROM ApprovalRequests WHERE Status='Pending' ORDER BY CreatedAt");
        }

        public static bool ReviewApproval(string requestId, bool approve, string note, out string error)
        {
            error = null;
            requestId = requestId?.Trim();
            if (string.IsNullOrEmpty(requestId))
            {
                error = "Missing approval request.";
                return false;
            }

            var dt = Query(
                "SELECT * FROM ApprovalRequests WHERE RequestId=@id AND Status='Pending' LIMIT 1",
                new SqliteParameter("@id", requestId));
            if (dt.Rows.Count == 0)
            {
                error = "Approval request not found or already reviewed.";
                return false;
            }

            var row = dt.Rows[0];
            var reviewer = GetTransactionActor();
            if (!approve)
            {
                Execute(
                    "UPDATE ApprovalRequests SET Status='Rejected', ReviewedBy=@by, ReviewNote=@n, ReviewedAt=datetime('now','localtime') WHERE RequestId=@id",
                    new SqliteParameter("@by", reviewer),
                    new SqliteParameter("@n", (object)note ?? DBNull.Value),
                    new SqliteParameter("@id", requestId));
                LogAudit("Approvals", "Rejected", reviewer, requestId + " " + note);
                return true;
            }

            var op = row["OperationType"]?.ToString();
            var account = row["AccountNumber"]?.ToString();
            var related = row["RelatedAccountNumber"] == DBNull.Value ? null : row["RelatedAccountNumber"]?.ToString();
            var amount = Convert.ToDecimal(row["Amount"]);
            var requestedBy = row["RequestedBy"]?.ToString();

            bool ok;
            string opError;
            if (string.Equals(op, "Deposit", StringComparison.OrdinalIgnoreCase))
                ok = ProcessDepositImmediate(account, amount, requestedBy, out opError);
            else if (string.Equals(op, "Withdraw", StringComparison.OrdinalIgnoreCase))
                ok = ProcessWithdrawImmediate(account, amount, requestedBy, out opError);
            else if (string.Equals(op, "Transfer", StringComparison.OrdinalIgnoreCase))
                ok = ProcessTransferImmediate(account, related, amount, requestedBy, out opError);
            else
            {
                error = "Unknown operation type.";
                return false;
            }

            if (!ok)
            {
                error = opError;
                return false;
            }

            Execute(
                "UPDATE ApprovalRequests SET Status='Approved', ReviewedBy=@by, ReviewNote=@n, ReviewedAt=datetime('now','localtime') WHERE RequestId=@id",
                new SqliteParameter("@by", reviewer),
                new SqliteParameter("@n", (object)note ?? DBNull.Value),
                new SqliteParameter("@id", requestId));
            LogAudit("Approvals", "Approved", reviewer, requestId);
            return true;
        }

        public static bool ProcessDepositImmediate(string accountNumber, decimal amount, string handledBy, out string error)
            => ProcessDepositCore(accountNumber, amount, handledBy, skipApproval: true, out error);

        public static bool ProcessWithdrawImmediate(string accountNumber, decimal amount, string handledBy, out string error)
            => ProcessWithdrawCore(accountNumber, amount, handledBy, skipApproval: true, out error);

        public static bool ProcessTransferImmediate(string source, string dest, decimal amount, string handledBy, out string error)
            => ProcessTransferCore(source, dest, amount, handledBy, skipApproval: true, out error);

        public static DataTable GetLedgerEntries(int limit = 200)
        {
            return Query(
                $"SELECT EntryId, TransactionId, AccountNumber, EntryType, Amount, Description, CreatedAt, CreatedBy " +
                $"FROM LedgerEntries ORDER BY CreatedAt DESC, Id DESC LIMIT {limit}");
        }

        public static DataTable GetAccountStatement(string accountNumber, DateTime? from = null, DateTime? to = null)
        {
            accountNumber = accountNumber?.Trim();
            var sql =
                "SELECT TransactionId, Type, Amount, Status, HandledBy, RelatedAccountNumber, TransferDirection, CreatedAt " +
                "FROM Transactions WHERE AccountNumber=@a";
            if (from.HasValue) sql += " AND CreatedAt >= @from";
            if (to.HasValue) sql += " AND CreatedAt < @to";
            sql += " ORDER BY CreatedAt";

            return Query(sql,
                new SqliteParameter("@a", accountNumber ?? ""),
                new SqliteParameter("@from", (object)from?.ToString("yyyy-MM-dd HH:mm:ss") ?? DBNull.Value),
                new SqliteParameter("@to", (object)to?.ToString("yyyy-MM-dd HH:mm:ss") ?? DBNull.Value));
        }

        public static bool BackupDatabase(string destinationFile, out string error)
        {
            error = null;
            try
            {
                if (string.IsNullOrWhiteSpace(destinationFile))
                {
                    error = "Choose a backup file path.";
                    return false;
                }

                var dir = Path.GetDirectoryName(destinationFile);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                var dbPath = DatabaseConfig.GetDatabaseFilePath();
                File.Copy(dbPath, destinationFile, overwrite: true);
                LogAudit("System", "DatabaseBackup", GetTransactionActor(), destinationFile);
                return true;
            }
            catch (Exception ex)
            {
                error = "Backup failed: " + ex.Message;
                LogDbError("BackupDatabase", null, ex);
                return false;
            }
        }

        public static bool RestoreDatabase(string backupFile, out string error)
        {
            error = null;
            try
            {
                if (string.IsNullOrWhiteSpace(backupFile) || !File.Exists(backupFile))
                {
                    error = "Backup file not found.";
                    return false;
                }

                DatabaseConfig.ClearCache();
                var dbPath = DatabaseConfig.GetDatabaseFilePath();
                SqliteConnection.ClearAllPools();
                File.Copy(backupFile, dbPath, overwrite: true);
                LogAudit("System", "DatabaseRestore", GetTransactionActor(), backupFile);
                return true;
            }
            catch (Exception ex)
            {
                error = "Restore failed: " + ex.Message;
                LogDbError("RestoreDatabase", null, ex);
                return false;
            }
        }
    }
}
