// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using AnointedAutomation.Payments.Transactions;
using Xunit;

namespace AnointedAutomation.Payments.Tests.Transactions
{
    /// <summary>
    /// Proves the internal reference format: 30 characters, the gtx_ prefix, 26 Crockford base32 characters and
    /// practical uniqueness over ten thousand calls.
    /// </summary>
    public class InternalReferenceGeneratorTests
    {
        /// <summary>
        /// Proves validation rejects a wrong prefix or a wrong length at the boundaries.
        /// </summary>
        /// <param name="reference">The candidate reference.</param>
        [Theory]
        [InlineData("abc_0123456789ABCDEFGHJKMNPQRS")]
        [InlineData("gtx_0123456789ABCDEFGHJKMNPQR")]
        [InlineData("gtx_0123456789ABCDEFGHJKMNPQRST")]
        [InlineData("gtx_0123456789abcdefghjkmnpqrs")]
        [InlineData("gtx_0123456789ABCDEFGHJKMNPQRI")]
        public void IsValid_WrongPrefixOrLength_False(string reference)
        {
            Assert.False(InternalReferenceGenerator.IsValid(reference));
        }

        /// <summary>
        /// Proves ten thousand generated references are all valid and unique (no collision in 16 random bytes).
        /// </summary>
        [Fact]
        public void Next_TenThousandCalls_AllUniqueAndValid()
        {
            HashSet<string> references = new HashSet<string>();

            for (int index = 0; index < 10000; index++)
            {
                string reference = InternalReferenceGenerator.Next();

                Assert.True(InternalReferenceGenerator.IsValid(reference));
                Assert.True(references.Add(reference));
            }
        }

    }
}
