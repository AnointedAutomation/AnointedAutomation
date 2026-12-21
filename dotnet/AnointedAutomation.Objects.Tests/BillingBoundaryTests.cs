// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Enums;
using AnointedAutomation.Objects.Billing;
using Xunit;

namespace AnointedAutomation.Objects.Tests
{
    public sealed class BillingBoundaryTests
    {
        [Theory]
        [InlineData("4-123", CardType.Visa)]
        [InlineData("2220", CardType.Unknown)]
        [InlineData("2221", CardType.MasterCard)]
        [InlineData("2720", CardType.MasterCard)]
        [InlineData("2721", CardType.Unknown)]
        [InlineData("3500", CardType.Unknown)]
        [InlineData("3528", CardType.JCB)]
        [InlineData("3589", CardType.JCB)]
        [InlineData("3590", CardType.Unknown)]
        [InlineData("3700", CardType.AmericanExpress)]
        [InlineData("3050", CardType.DinersClub)]
        [InlineData("3060", CardType.Unknown)]
        [InlineData("6440", CardType.Discover)]
        [InlineData("6490", CardType.Discover)]
        [InlineData("6200", CardType.UnionPay)]
        [InlineData("6763", CardType.Maestro)]
        public void DetectCardType_PreservesPrefixBoundaries(string prefix, CardType expected)
        {
            Assert.Equal(expected, CreditCard.DetectCardType(prefix));
        }

        [Theory]
        [InlineData("1234567890123456", "1234********3456")]
        [InlineData("cvv: 123", "cvv: ***")]
        [InlineData("123-45-6789", "***-**-6789")]
        [InlineData("routing_number: 123456789", "routing_number: *********")]
        [InlineData("account_number: 12345678", "account_number: ****5678")]
        [InlineData("api_key: abcdefghijklmnop", "api_key: abcdefgh********")]
        public void MaskSensitiveData_PreservesRedaction(string input, string expected)
        {
            Assert.Equal(expected, PaymentAuditLog.MaskSensitiveData(input));
        }
    }
}
