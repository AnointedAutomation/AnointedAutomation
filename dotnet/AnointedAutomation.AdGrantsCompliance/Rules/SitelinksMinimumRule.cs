// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// The account must hold at least two unique enabled sitelink assets. Two assets are one asset when their text and
    /// their final URL match, so two copies of the same sitelink do not count twice. At account level every enabled asset
    /// counts, campaign level and account level together; with
    /// <see cref="ComplianceOptions.SitelinksPerCampaign"/> each enabled campaign needs two counting its own and the
    /// account level assets.
    /// </summary>
    public sealed class SitelinksMinimumRule : AdGrantsRule
    {
        /// <summary>The least number of unique enabled sitelink assets the policy requires.</summary>
        public const int Minimum = 2;

        /// <summary>The fix the finding names.</summary>
        public const string Fix = "Add sitelink assets with different text and landing pages.";

        private readonly bool _perCampaign;

        /// <summary>Creates the rule.</summary>
        /// <param name="SitelinksPerCampaign">
        /// True to judge each enabled campaign on its own assets plus the account level ones, false to judge the whole
        /// account at once.
        /// </param>
        public SitelinksMinimumRule(bool SitelinksPerCampaign)
            : base(
                "sitelinks.minimum",
                "At least 2 unique sitelink assets",
                AdGrantSeverity.Error,
                PolicySources.AccountManagement,
                FindingConfidence.Confirmed,
                "The account holds at least 2 unique enabled sitelink assets with different text and landing pages.",
                "Sitelinks take a person to the page they want and make the ad larger, which raises the click-through rate.")
        {
            _perCampaign = SitelinksPerCampaign;
        }

        /// <summary>True when the rule judges each enabled campaign instead of the whole account.</summary>
        public bool SitelinksPerCampaign { get { return _perCampaign; } }

        /// <summary>Reports the account, or each enabled campaign, with fewer than two unique enabled sitelink assets.</summary>
        /// <param name="snapshot">The exported account. Not null.</param>
        /// <returns>One finding per scope under the minimum, in export order.</returns>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        public override IReadOnlyList<AdGrantsFinding> Evaluate(AccountSnapshot snapshot)
        {
            RequireSnapshot(snapshot);
            List<AdGrantsFinding> findings = new List<AdGrantsFinding>();
            if (!_perCampaign)
            {
                int unique = CountUnique(snapshot, null);
                if (unique < Minimum)
                {
                    findings.Add(Finding(AdGrantSeverity.Error, Message("The account", unique), null));
                }

                return findings.AsReadOnly();
            }

            for (int i = 0; i < snapshot.Campaigns.Count; i++)
            {
                CampaignData campaign = snapshot.Campaigns[i];
                if (campaign.status != EntityStatus.Enabled)
                {
                    continue;
                }

                int unique = CountUnique(snapshot, campaign.Name);
                if (unique < Minimum)
                {
                    findings.Add(Finding(AdGrantSeverity.Error, Message("Campaign '" + campaign.Name + "'", unique), campaign.Name));
                }
            }

            return findings.AsReadOnly();
        }

        internal static int CountUnique(AccountSnapshot snapshot, string? campaignName)
        {
            HashSet<SitelinkKey> keys = new HashSet<SitelinkKey>();
            for (int i = 0; i < snapshot.Sitelinks.Count; i++)
            {
                SitelinkAsset asset = snapshot.Sitelinks[i];
                if (asset.status != EntityStatus.Enabled)
                {
                    continue;
                }
                if (campaignName != null && asset.campaignName != null
                    && !string.Equals(asset.campaignName, campaignName, StringComparison.Ordinal))
                {
                    continue;
                }

                keys.Add(new SitelinkKey(asset.Text, asset.FinalUrl));
            }

            return keys.Count;
        }

        private static string Message(string Scope, int unique)
        {
            return Scope + " has " + unique.ToString(CultureInfo.InvariantCulture)
                + " unique enabled sitelink asset(s); the policy requires at least "
                + Minimum.ToString(CultureInfo.InvariantCulture) + ". Fix: " + Fix;
        }

        /// <summary>The text and final URL an asset is counted by, so two copies of one sitelink count once.</summary>
        private sealed class SitelinkKey : IEquatable<SitelinkKey>
        {
            internal SitelinkKey(string Text, string FinalUrl)
            {
                this.Text = Text.Trim().ToLowerInvariant();
                this.FinalUrl = FinalUrl.Trim();
            }

            internal string Text { get; }

            internal string FinalUrl { get; }

            public bool Equals(SitelinkKey? other)
            {
                if (other == null)
                {
                    return false;
                }

                return string.Equals(this.Text, other.Text, StringComparison.Ordinal)
                    && string.Equals(this.FinalUrl, other.FinalUrl, StringComparison.Ordinal);
            }

            public override bool Equals(object? obj)
            {
                SitelinkKey? other = obj as SitelinkKey;
                if (other == null)
                {
                    return false;
                }

                return this.Equals(other);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(
                    StringComparer.Ordinal.GetHashCode(this.Text),
                    StringComparer.Ordinal.GetHashCode(this.FinalUrl));
            }
        }
    }
}
