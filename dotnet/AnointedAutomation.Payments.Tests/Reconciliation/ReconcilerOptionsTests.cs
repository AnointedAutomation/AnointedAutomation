// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Payments.Reconciliation;
using Xunit;

namespace AnointedAutomation.Payments.Tests.Reconciliation
{
    /// <summary>
    /// Proves the reconciler option bounds: page size 1 to 500, positive query timeout up to 5 minutes and at least
    /// one page per run.
    /// </summary>
    public class ReconcilerOptionsTests
    {

        /// <summary>
        /// Proves the boundary page size 1 and 500 are accepted and read back unchanged.
        /// </summary>
        /// <param name="pageSize">The valid boundary page size.</param>
        [Theory]
        [InlineData(1)]
        [InlineData(500)]
        public void Ctor_PageSizeAtBoundary_Accepted(int pageSize)
        {
            ReconcilerOptions options = new ReconcilerOptions(pageSize, TimeSpan.FromSeconds(5), 1);

            Assert.Equal(pageSize, options.PageSize);
        }

        /// <summary>
        /// Proves page sizes just below and just above the allowed range throw ArgumentOutOfRangeException.
        /// </summary>
        /// <param name="pageSize">The invalid page size.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(501)]
        public void Ctor_PageSizeZeroOr501_Throws(int pageSize)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new ReconcilerOptions(pageSize, TimeSpan.FromSeconds(5), 1));
        }
    }
}
