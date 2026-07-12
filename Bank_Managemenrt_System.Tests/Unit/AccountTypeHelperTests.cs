using Bank_Managemenrt_System;
using Xunit;

namespace Bank_Managemenrt_System.Tests.Unit
{
    public class AccountTypeHelperTests
    {
        [Theory]
        [InlineData("current", "Current")]
        [InlineData("CURRENT", "Current")]
        [InlineData("savings", "Savings")]
        [InlineData("Saving", "Savings")]
        [InlineData(null, "Savings")]
        [InlineData("", "Savings")]
        public void Normalize_ReturnsExpectedType(string input, string expected)
        {
            Assert.Equal(expected, AccountTypeHelper.Normalize(input));
        }
    }
}
