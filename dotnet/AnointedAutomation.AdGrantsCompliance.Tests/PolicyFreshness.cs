// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.AdGrantsCompliance;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{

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
