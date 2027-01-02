// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.AdGrantsCompliance;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    /// <summary>
    /// Checks how old the policy pages this kit cites are. A rule whose page was last checked more than 180 days before
    /// the release date is reported as stale, so a release cannot ship on a citation nobody re-read.
    /// </summary>
    public class PolicyFreshnessTests
    {

        /// <summary>
        /// Proves that the staleness helper notices an old date and accepts a recent one, so the nudge above is not
        /// passing by accident.
        /// </summary>
        [Fact]
        public void VerifiedOn_Stale_Detected()
        {
            Assert.True(PolicyFreshness.IsStale(new DateOnly(2026, 12, 9), new DateOnly(2027, 7, 1)));
            Assert.False(PolicyFreshness.IsStale(new DateOnly(2026, 12, 9), new DateOnly(2027, 6, 1)));
        }
        /// <summary>
        /// Proves that every cited policy page was verified within 180 days of the clock this test fixes at 2026-12-10,
        /// so the shipped citations are current. Move that date to the release date and re-verify the pages when a release
        /// gets this finding.
        /// </summary>
        [Fact]
        public void VerifiedOn_Within180Days()
        {
            DateOnly today = DateOnly.FromDateTime(new FixedClock(2026, 12, 10).GetUtcNow().UtcDateTime);

            for (int i = 0; i < PolicySources.All.Count; i++)
            {
                PolicySource source = PolicySources.All[i];
                Assert.False(
                    PolicyFreshness.IsStale(source.verifiedOn, today),
                    "The policy page '" + source.Id + "' was verified on "
                        + source.verifiedOn.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)
                        + ", more than 180 days before 2026-12-10. Re-verify the page and move PolicySources.VerifiedOn.");
            }
        }
    }
}
