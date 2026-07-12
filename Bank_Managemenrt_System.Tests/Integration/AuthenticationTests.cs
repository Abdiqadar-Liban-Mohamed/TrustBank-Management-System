using Bank_Managemenrt_System;
using Bank_Managemenrt_System.Tests.Infrastructure;
using Xunit;

namespace Bank_Managemenrt_System.Tests.Integration
{
    [Collection("Database")]
    public class AuthenticationTests
    {
        public AuthenticationTests(TestDatabaseFixture _)
        {
        }

        [Fact]
        public void AuthenticateUser_ValidClientCredentials()
        {
            Assert.True(DataAccess.AuthenticateUser(
                TestDatabaseFixture.TestClientUsername,
                TestDatabaseFixture.TestClientPassword,
                "Client"));
        }

        [Fact]
        public void AuthenticateUser_RejectsWrongPassword()
        {
            Assert.False(DataAccess.AuthenticateUser(
                TestDatabaseFixture.TestClientUsername,
                "wrong",
                "Client"));
        }

        [Fact]
        public void AuthenticateUser_RejectsWrongRole()
        {
            Assert.False(DataAccess.AuthenticateUser(
                TestDatabaseFixture.TestClientUsername,
                TestDatabaseFixture.TestClientPassword,
                "Admin"));
        }

        [Fact]
        public void ChangePassword_UpdatesCredentials()
        {
            const string newPass = "newpass9";
            Assert.True(DataAccess.ChangePassword(
                TestDatabaseFixture.TestClientUsername,
                TestDatabaseFixture.TestClientPassword,
                newPass,
                out var error), error);

            Assert.True(DataAccess.VerifyPassword(TestDatabaseFixture.TestClientUsername, newPass));

            Assert.True(DataAccess.ChangePassword(
                TestDatabaseFixture.TestClientUsername,
                newPass,
                TestDatabaseFixture.TestClientPassword,
                out error), error);
        }

        [Fact]
        public void SetUserDisabled_BlocksAuthentication()
        {
            Assert.True(DataAccess.SetUserDisabled(TestDatabaseFixture.TestEmployeeUsername, true, out var error), error);
            Assert.True(DataAccess.IsUserDisabled(TestDatabaseFixture.TestEmployeeUsername));
            Assert.False(DataAccess.AuthenticateUser(TestDatabaseFixture.TestEmployeeUsername, "emppass1", "Employee"));

            Assert.True(DataAccess.SetUserDisabled(TestDatabaseFixture.TestEmployeeUsername, false, out error), error);
            Assert.True(DataAccess.AuthenticateUser(TestDatabaseFixture.TestEmployeeUsername, "emppass1", "Employee"));
        }
    }
}
