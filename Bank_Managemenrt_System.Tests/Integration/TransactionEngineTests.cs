using System;
using System.Data;
using System.Linq;
using Bank_Managemenrt_System;
using Bank_Managemenrt_System.Tests.Infrastructure;
using Xunit;

namespace Bank_Managemenrt_System.Tests.Integration
{
    [Collection("Database")]
    public class TransactionEngineTests
    {
        public TransactionEngineTests(TestDatabaseFixture _)
        {
        }

        [Fact]
        public void ProcessDeposit_IncreasesBalanceAndRecordsTransaction()
        {
            var before = GetBalance(TestDatabaseFixture.TestClientAccount);
            Assert.True(DataAccess.ProcessDeposit(TestDatabaseFixture.TestClientAccount, 100m, "tester", out var error), error);

            Assert.Equal(before + 100m, GetBalance(TestDatabaseFixture.TestClientAccount));
            Assert.Contains(DataAccess.GetAccountTransactions(TestDatabaseFixture.TestClientAccount).Rows.Cast<DataRow>(),
                r => r["Type"].ToString() == "Deposit" && Convert.ToDecimal(r["Amount"]) == 100m);
        }

        [Fact]
        public void ProcessWithdraw_DecreasesBalance()
        {
            var before = GetBalance(TestDatabaseFixture.TestClientAccount);
            Assert.True(DataAccess.ProcessWithdraw(TestDatabaseFixture.TestClientAccount, 50m, "tester", out var error), error);
            Assert.Equal(before - 50m, GetBalance(TestDatabaseFixture.TestClientAccount));
        }

        [Fact]
        public void ProcessWithdraw_RejectsInsufficientFunds()
        {
            Assert.False(DataAccess.ProcessWithdraw(TestDatabaseFixture.TestClientAccount, 999999m, "tester", out var error));
            Assert.Contains("Insufficient", error, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void ProcessTransfer_MovesFundsBetweenAccounts()
        {
            var srcBefore = GetBalance(TestDatabaseFixture.TestClientAccount);
            var dstBefore = GetBalance(TestDatabaseFixture.TestClient2Account);

            Assert.True(DataAccess.ProcessTransfer(
                TestDatabaseFixture.TestClientAccount,
                TestDatabaseFixture.TestClient2Account,
                75m,
                "tester",
                out var error), error);

            Assert.Equal(srcBefore - 75m, GetBalance(TestDatabaseFixture.TestClientAccount));
            Assert.Equal(dstBefore + 75m, GetBalance(TestDatabaseFixture.TestClient2Account));
        }

        [Fact]
        public void ProcessTransfer_RejectsSameAccount()
        {
            Assert.False(DataAccess.ProcessTransfer(
                TestDatabaseFixture.TestClientAccount,
                TestDatabaseFixture.TestClientAccount,
                10m,
                "tester",
                out var error));
            Assert.Contains("different", error, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void ProcessDeposit_RejectsInvalidAmount()
        {
            Assert.False(DataAccess.ProcessDeposit(TestDatabaseFixture.TestClientAccount, 0m, "tester", out var error));
            Assert.False(string.IsNullOrWhiteSpace(error));
        }

        private static decimal GetBalance(string accountNumber)
        {
            var row = DataAccess.GetAccountByNumber(accountNumber);
            return Convert.ToDecimal(row["Balance"]);
        }
    }
}
