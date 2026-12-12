// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// Each campaign must hold at least two ad groups.
    /// </summary>
    public sealed class AdGroupsPerCampaignRule : AdGrantsRule
    {
        /// <summary>Creates the rule.</summary>
        public AdGroupsPerCampaignRule()
            : base(
                "ad-groups-per-campaign",
                "Each campaign has at least two ad groups",
                AdGrantSeverity.Error,
                PolicySources.ComplianceGuide,
                FindingConfidence.Confirmed)
        {
        }

        /// <summary>Reports every campaign with fewer than two ad groups.</summary>
        /// <param name="snapshot">The exported account. Not null.</param>
        /// <returns>One finding per campaign, in export order.</returns>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        public override IReadOnlyList<AdGrantsFinding> Evaluate(AccountSnapshot snapshot)
        {
            RequireSnapshot(snapshot);
            List<AdGrantsFinding> findings = new List<AdGrantsFinding>();
            for (int i = 0; i < snapshot.Campaigns.Count; i++)
            {
                CampaignData campaign = snapshot.Campaigns[i];
                if (campaign.AdGroups.Count >= 2)
                {
                    continue;
                }

                string message = "Campaign '" + campaign.Name + "' has "
                    + campaign.AdGroups.Count.ToString(CultureInfo.InvariantCulture)
                    + " ad group(s). Add a second ad group with its own ads and keywords.";
                findings.Add(Finding(AdGrantSeverity.Error, message, campaign.Name));
            }

            return findings.AsReadOnly();
        }
    }
}
