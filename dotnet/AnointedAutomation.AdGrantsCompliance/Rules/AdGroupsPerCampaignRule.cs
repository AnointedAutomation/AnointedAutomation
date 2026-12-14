// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// An enabled campaign must hold at least two enabled ad groups, as the compliance guide asks: "Create at least 2 ad
    /// groups per campaign". A Smart or Performance Max campaign is not checked, because the account does not build its
    /// ad groups. Only a campaign and an ad group the export reports as enabled are counted; a paused, removed or
    /// unstated state does not count.
    /// </summary>
    public sealed class AdGroupsPerCampaignRule : AdGrantsRule
    {
        /// <summary>Creates the rule.</summary>
        public AdGroupsPerCampaignRule()
            : base(
                "structure.ad-groups-per-campaign",
                "At least 2 ad groups per campaign",
                AdGrantSeverity.Error,
                PolicySources.ComplianceGuide,
                FindingConfidence.Confirmed,
                "The compliance guide asks for at least 2 ad groups per campaign.",
                "Ad groups keep the keywords and the ads tightly themed, and one group cannot test or divide the message.")
        {
        }

        /// <summary>Reports every enabled campaign with fewer than two enabled ad groups.</summary>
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
                if (!campaign.isEnabled)
                {
                    continue;
                }
                if (campaign.type == CampaignType.Smart || campaign.type == CampaignType.PerformanceMax)
                {
                    continue;
                }

                int enabled = 0;
                for (int j = 0; j < campaign.AdGroups.Count; j++)
                {
                    if (campaign.AdGroups[j].isEnabled)
                    {
                        enabled++;
                    }
                }

                if (enabled >= 2)
                {
                    continue;
                }

                string message = "Campaign '" + campaign.Name + "' has "
                    + enabled.ToString(CultureInfo.InvariantCulture)
                    + " enabled ad group(s); the policy requires at least 2. Add a second ad group with its own tightly"
                    + " themed keywords and ads, or merge this campaign into another.";
                findings.Add(Finding(AdGrantSeverity.Error, message, campaign.Name));
            }

            return findings.AsReadOnly();
        }
    }
}
