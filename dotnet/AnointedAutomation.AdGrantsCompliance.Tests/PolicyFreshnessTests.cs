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
    }

    /// <summary>
    /// The 180 day rule the freshness test applies to every cited policy page.
    /// </summary>
    internal static class PolicyFreshness
    {
        /// <summary>The number of days after which a citation needs another look.</summary>
        internal static readonly int MaxAgeDays = 180;

        /// <summary>Tells whether a citation is older than the allowed age.</summary>
        /// <param name="verifiedOn">The date the policy page was last checked.</param>
        /// <param name="today">The date to judge it against.</param>
        /// <returns>True when the citation is more than <see cref="MaxAgeDays"/> days old.</returns>
        /// <exception cref="ArgumentException">A date is the default date.</exception>
        internal static bool IsStale(DateOnly verifiedOn, DateOnly today)
        {
            if (verifiedOn == default)
            {
                throw new ArgumentException("A staleness check needs the date the page was verified.", nameof(verifiedOn));
            }
            if (today == default)
            {
                throw new ArgumentException("A staleness check needs the date to judge against.", nameof(today));
            }

            return today.DayNumber - verifiedOn.DayNumber > MaxAgeDays;
        }
    }
}
