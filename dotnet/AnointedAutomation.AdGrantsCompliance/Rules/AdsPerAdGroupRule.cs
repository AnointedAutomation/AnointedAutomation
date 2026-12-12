// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// Each ad group should hold at least two enabled ads. The current compliance guide does not state this minimum, and
    /// a third-party summary says ad groups with an active responsive search ad were exempted, so the rule is a
    /// warning, it can be switched off, and it is marked unconfirmed.
    /// </summary>
    public sealed class AdsPerAdGroupRule : AdGrantsRule
    {
        private readonly bool _required;
        private readonly bool _exemptResponsiveSearch;

        /// <summary>Creates the rule.</summary>
        /// <param name="required">True to report an ad group with fewer than two enabled ads.</param>
        /// <param name="exemptResponsiveSearch">True to skip an ad group that holds an enabled responsive search ad.</param>
        public AdsPerAdGroupRule(bool required, bool exemptResponsiveSearch)
            : base(
                "ads-per-ad-group",
                "Each ad group holds at least two ads",
                AdGrantSeverity.Warning,
                PolicySources.ComplianceGuide,
                FindingConfidence.Unconfirmed)
        {
            _required = required;
            _exemptResponsiveSearch = exemptResponsiveSearch;
        }

        /// <summary>True when the rule reports an ad group with fewer than two enabled ads.</summary>
        public bool required { get { return _required; } }

        /// <summary>True when an ad group with an enabled responsive search ad is skipped.</summary>
        public bool exemptResponsiveSearch { get { return _exemptResponsiveSearch; } }

        /// <summary>Reports every ad group with fewer than two enabled ads.</summary>
        /// <param name="snapshot">The exported account. Not null.</param>
        /// <returns>One finding per ad group, in export order.</returns>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        public override IReadOnlyList<AdGrantsFinding> Evaluate(AccountSnapshot snapshot)
        {
            RequireSnapshot(snapshot);
            List<AdGrantsFinding> findings = new List<AdGrantsFinding>();
            if (!_required)
            {
                return findings.AsReadOnly();
            }

            for (int i = 0; i < snapshot.Campaigns.Count; i++)
            {
                CampaignData campaign = snapshot.Campaigns[i];
                for (int j = 0; j < campaign.AdGroups.Count; j++)
                {
                    AdGroupData adGroup = campaign.AdGroups[j];
                    int enabled = adGroup.EnabledAdCount();
                    if (enabled >= 2)
                    {
                        continue;
                    }
                    if (_exemptResponsiveSearch && adGroup.HasEnabledResponsiveSearchAd)
                    {
                        continue;
                    }

                    string message = "Ad group '" + adGroup.Name + "' in campaign '" + campaign.Name + "' has "
                        + enabled.ToString(CultureInfo.InvariantCulture)
                        + " enabled ad(s). Add a second ad so the ad group can rotate.";
                    findings.Add(Finding(AdGrantSeverity.Warning, message, adGroup.Name));
                }
            }

            return findings.AsReadOnly();
        }
    }
}
