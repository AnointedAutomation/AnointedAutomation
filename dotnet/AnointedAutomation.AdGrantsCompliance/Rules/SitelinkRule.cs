// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// The account must hold at least two unique sitelink assets.
    /// </summary>
    public sealed class SitelinkRule : AdGrantsRule
    {
        private readonly int _minimum;

        /// <summary>Creates the rule.</summary>
        /// <param name="minimumSitelinks">The least number of sitelink assets, not negative. The policy value is 2.</param>
        /// <exception cref="ArgumentException">The minimum is negative.</exception>
        public SitelinkRule(int minimumSitelinks)
            : base(
                "sitelinks",
                "The account holds at least two sitelink assets",
                AdGrantSeverity.Error,
                PolicySources.AccountManagement,
                FindingConfidence.Confirmed,
                "The account holds at least 2 sitelink assets.",
                "Sitelinks take a person to the page they want and make the ad larger, which raises the click-through rate.")
        {
            if (minimumSitelinks < 0)
            {
                throw new ArgumentException("A sitelink minimum is not negative.", nameof(minimumSitelinks));
            }

            _minimum = minimumSitelinks;
        }

        /// <summary>The least number of sitelink assets.</summary>
        public int minimumSitelinks { get { return _minimum; } }

        /// <summary>
        /// Reports a sitelink count below the minimum. When the account is below the new rule's minimum of unique enabled
        /// assets, this rule defers to <see cref="SitelinksMinimumRule"/> so one shortfall gives one finding.
        /// </summary>
        /// <param name="snapshot">The exported account. Not null.</param>
        /// <returns>One finding, or none when the count is enough or the new rule owns the shortfall.</returns>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        public override IReadOnlyList<AdGrantsFinding> Evaluate(AccountSnapshot snapshot)
        {
            RequireSnapshot(snapshot);
            List<AdGrantsFinding> findings = new List<AdGrantsFinding>();
            if (SitelinksMinimumRule.CountUnique(snapshot, null) < SitelinksMinimumRule.Minimum)
            {
                return findings.AsReadOnly();
            }
            if (snapshot.sitelinkAssets >= _minimum)
            {
                return findings.AsReadOnly();
            }

            string message = "The account has " + snapshot.sitelinkAssets.ToString(CultureInfo.InvariantCulture)
                + " sitelink asset(s). Add at least " + _minimum.ToString(CultureInfo.InvariantCulture)
                + " unique sitelinks so each ad shows more places to go.";
            findings.Add(Finding(AdGrantSeverity.Error, message, null));
            return findings.AsReadOnly();
        }
    }
}
