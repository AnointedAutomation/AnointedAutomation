// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// A campaign must use the presence location setting. A campaign on the presence or interest setting shows its ads to
    /// people who only showed interest in the targeted places, which breaks the account management policy. The targets
    /// themselves are judged by <see cref="GeoMissingRule"/> and <see cref="GeoServiceAreaRule"/>.
    /// </summary>
    public sealed class GeoTargetingRule : AdGrantsRule
    {
        /// <summary>Creates the rule.</summary>
        public GeoTargetingRule()
            : base(
                "geo-targeting",
                "Campaigns use proper location settings and specific geo-targeting",
                AdGrantSeverity.Error,
                PolicySources.AccountManagement,
                FindingConfidence.Confirmed)
        {
        }

        /// <summary>Reports a campaign that does not use the presence location setting.</summary>
        /// <param name="snapshot">The exported account. Not null.</param>
        /// <returns>One finding per campaign problem, in export order.</returns>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        public override IReadOnlyList<AdGrantsFinding> Evaluate(AccountSnapshot snapshot)
        {
            RequireSnapshot(snapshot);
            List<AdGrantsFinding> findings = new List<AdGrantsFinding>();
            for (int i = 0; i < snapshot.Campaigns.Count; i++)
            {
                CampaignData campaign = snapshot.Campaigns[i];
                if (campaign.status != CampaignStatus.Enabled)
                {
                    continue;
                }

                if (campaign.geoSetting != GeoSetting.Presence)
                {
                    string message = "Campaign '" + campaign.Name + "' targets presence or interest. Ad Grants requires"
                        + " the presence setting, so people outside your area are not shown the ads.";
                    findings.Add(Finding(AdGrantSeverity.Error, message, campaign.Name));
                }
            }

            return findings.AsReadOnly();
        }
    }
}
