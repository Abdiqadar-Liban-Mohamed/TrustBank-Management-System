using Bank_Managemenrt_System;
using Xunit;

namespace Bank_Managemenrt_System.Tests.Unit
{
    public class DataAccessFormattingTests
    {
        [Theory]
        [InlineData("TXN-10001", "TXN-10001")]
        [InlineData(null, "—")]
        [InlineData("", "—")]
        [InlineData("42", "TXN-10042")]
        public void FormatTransactionId_FormatsCorrectly(string raw, string expected)
        {
            Assert.Equal(expected, DataAccess.FormatTransactionId(raw));
        }

        [Fact]
        public void FormatGuarantorCollateral_CombinesValues()
        {
            var result = DataAccess.FormatGuarantorCollateral("Ali Hassan", "Land deed");
            Assert.Contains("Guarantor: Ali Hassan", result);
            Assert.Contains("Collateral: Land deed", result);
        }

        [Fact]
        public void FormatGuarantorCollateral_ReturnsDashWhenEmpty()
        {
            Assert.Equal("—", DataAccess.FormatGuarantorCollateral(null, null));
        }
    }
}
