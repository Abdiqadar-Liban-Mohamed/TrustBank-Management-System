using System.Data;
using System.Linq;
using Bank_Managemenrt_System;
using Bank_Managemenrt_System.Tests.Infrastructure;
using Xunit;

namespace Bank_Managemenrt_System.Tests.Integration
{
    [Collection("Database")]
    public class FinanceLoanAndClientTests
    {
        public FinanceLoanAndClientTests(TestDatabaseFixture _)
        {
        }

        [Fact]
        public void GetClientAccounts_ReturnsLinkedAccounts()
        {
            var accounts = DataAccess.GetClientAccounts(TestDatabaseFixture.TestClientUsername);
            Assert.Equal(2, accounts.Rows.Count);
            Assert.Contains(accounts.Rows.Cast<DataRow>(),
                r => r["AccountNumber"].ToString() == TestDatabaseFixture.TestClientAccount);
        }

        [Fact]
        public void GetClientLoans_ReturnsLoanForClient()
        {
            var loans = DataAccess.GetClientLoans(TestDatabaseFixture.TestClientUsername);
            Assert.NotEmpty(loans.Rows.Cast<DataRow>());
            Assert.Contains(loans.Rows.Cast<DataRow>(), r => r["LoanId"].ToString() == "LN-TEST01");
        }

        [Fact]
        public void GetAllLoans_IncludesSeededLoan()
        {
            var loans = DataAccess.GetAllLoans();
            Assert.Contains(loans.Rows.Cast<DataRow>(), r => r["LoanId"].ToString() == "LN-TEST01");
        }

        [Fact]
        public void FinanceTotals_ReflectTransactions()
        {
            DataAccess.ProcessDeposit(TestDatabaseFixture.TestClientAccount, 25m, "finance_test", out _);
            Assert.True(DataAccess.GetTotalDeposits() >= 25m);
            Assert.True(DataAccess.GetEmployeeCount() >= 1);
            Assert.True(DataAccess.GetUserCount() >= 3);
        }

        [Fact]
        public void GetClientRecentTransactions_ReturnsClientActivity()
        {
            DataAccess.ProcessDeposit(TestDatabaseFixture.TestClientAccount, 15m, "client_tx_test", out _);
            var recent = DataAccess.GetClientRecentTransactions(TestDatabaseFixture.TestClientUsername, 5);
            Assert.NotEmpty(recent.Rows.Cast<DataRow>());
        }
    }
}
