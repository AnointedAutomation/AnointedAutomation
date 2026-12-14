// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.DonationReceipts.Rules;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// Covers #828: the caller-built insubstantial-benefit policy, whose limits the IRS changes every year, so the
    /// library holds no amount of its own and every test passes one.
    /// </summary>
    public class InsubstantialPolicyTests
    {
        /// <summary>
        /// Proves the three paths of the test: a low-cost article passes whatever the payment is, a benefit inside both
        /// the cap and the share of the payment passes, and a benefit over either limit fails.
        /// </summary>
        /// <param name="paymentMinor">The payment in integer minor units.</param>
        /// <param name="benefitValueMinor">The benefit value in integer minor units.</param>
        /// <param name="expected">The answer the policy must give.</param>
        [Theory]
        [InlineData(1000000L, 2500L, true)]
        [InlineData(10000L, 2501L, false)]
        [InlineData(10000L, 2000L, true)]
        [InlineData(20000L, 3999L, true)]
        [InlineData(100000L, 4000L, true)]
        [InlineData(100000L, 4001L, false)]
        public void IsInsubstantial_Cases(long paymentMinor, long benefitValueMinor, bool expected)
        {
            InsubstantialPolicy policy = new InsubstantialPolicy(2500L, 4000L, 2000);

            Assert.Equal(expected, policy.IsInsubstantial(paymentMinor, benefitValueMinor));
        }

        /// <summary>Proves the share of the payment is exactly a percentage: 20 percent of 100.00 is 20.00, not more.</summary>
        [Fact]
        public void IsInsubstantial_UsesIntegerPercentOfPayment()
        {
            InsubstantialPolicy policy = new InsubstantialPolicy(0L, 10000L, 2000);

            Assert.True(policy.IsInsubstantial(10000L, 2000L));
            Assert.False(policy.IsInsubstantial(10000L, 2001L));
            Assert.True(policy.IsInsubstantial(999L, 199L));
            Assert.False(policy.IsInsubstantial(999L, 200L));
        }

        /// <summary>Proves the limits are kept as the caller passed them, so no default hides a legal amount.</summary>
        [Fact]
        public void Constructor_KeepsTheCallerLimits()
        {
            InsubstantialPolicy policy = new InsubstantialPolicy(2500L, 12500L, 2000);

            Assert.Equal(2500L, policy.LowCostArticleMaxMinor);
            Assert.Equal(12500L, policy.MaxBenefitMinor);
            Assert.Equal(2000, policy.MaxPercentOfPaymentBasisPoints);
        }

        /// <summary>Proves a negative limit or a share outside 0 to 10000 is an argument error, not a silent zero.</summary>
        [Fact]
        public void Constructor_RejectsImpossibleLimits()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new InsubstantialPolicy(-1L, 4000L, 2000));
            Assert.Throws<ArgumentOutOfRangeException>(() => new InsubstantialPolicy(2500L, -1L, 2000));
            Assert.Throws<ArgumentOutOfRangeException>(() => new InsubstantialPolicy(2500L, 4000L, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new InsubstantialPolicy(2500L, 4000L, 10001));
        }

        /// <summary>Proves a negative amount is rejected, so money never moves backwards through the rule.</summary>
        [Fact]
        public void IsInsubstantial_RejectsNegativeAmounts()
        {
            InsubstantialPolicy policy = new InsubstantialPolicy(2500L, 4000L, 2000);

            Assert.Throws<ArgumentOutOfRangeException>(() => policy.IsInsubstantial(-1L, 1000L));
            Assert.Throws<ArgumentOutOfRangeException>(() => policy.IsInsubstantial(10000L, -1L));
        }
    }
}
