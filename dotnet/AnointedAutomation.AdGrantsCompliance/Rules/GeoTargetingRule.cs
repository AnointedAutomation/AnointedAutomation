// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// A campaign must use the presence location setting and target specific places. A campaign with no target, or one
    /// that targets everywhere or a whole country, is not specific enough; a campaign on the presence or interest
    /// setting breaks the account management policy.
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
                FindingConfidence.Confirmed,
                "Each campaign uses the presence setting and targets the cities or the region the organization serves.",
                "A presence or interest setting and a country-wide target spend the grant on people outside the community.")
        {
        }

        /// <summary>Reports a missing target, a broad target, and the wrong location setting.</summary>
        /// <param name="snapshot">The exported account. Not null.</param>
        /// <returns>One finding per campaign problem, in export order.</returns>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        public override IReadOnlyList<AdGrantsFinding> Evaluate(AccountSnapshot snapshot)
        {
            RequireSnapshot(snapshot);
            List<AdGrantsFinding> findings = new List<AdGrantsFinding>();
            for (int i = 0; i < snapshot.Campaigns.Count; i++)
            {
                AddCampaignFindings(snapshot.Campaigns[i], findings);
            }

            return findings.AsReadOnly();
        }

        private void AddCampaignFindings(CampaignData campaign, List<AdGrantsFinding> findings)
        {
            // Only the targets the ads show in count: a campaign that only excludes places shows everywhere.
            int includedTargets = CountIncludedTargets(campaign);
            if (includedTargets == 0 && campaign.status != EntityStatus.Enabled)
            {
                // GeoMissingRule reports an enabled campaign with no target, so this rule defers to it.
                string message = "Campaign '" + campaign.Name + "' has no location target. Add the cities or the"
                    + " region you serve.";
                findings.Add(Finding(AdGrantSeverity.Error, message, campaign.Name));
            }

            AddSettingFinding(campaign, findings);
            AddTargetFindings(campaign, findings);
        }

        private void AddSettingFinding(CampaignData campaign, List<AdGrantsFinding> findings)
        {
            // An export that states no location setting is no data, so it is not a presence or interest finding.
            if (campaign.geoSetting != GeoSetting.Unknown && campaign.geoSetting != GeoSetting.Presence)
            {
                string message = "Campaign '" + campaign.Name + "' targets presence or interest. Ad Grants requires"
                    + " the presence setting, so people outside your area are not shown the ads.";
                findings.Add(Finding(AdGrantSeverity.Error, message, campaign.Name));
            }
        }

        private void AddTargetFindings(CampaignData campaign, List<AdGrantsFinding> findings)
        {
            for (int j = 0; j < campaign.GeoTargets.Count; j++)
            {
                GeoTarget target = campaign.GeoTargets[j];
                if (!IsTargetReportable(campaign, target))
                {
                    continue;
                }

                string message = "Campaign '" + campaign.Name + "' targets '" + target.Name
                    + "', which is too broad. Target the cities or the region you serve.";
                findings.Add(Finding(AdGrantSeverity.Warning, message, campaign.Name + " / " + target.Name));
            }
        }

        private static int CountIncludedTargets(CampaignData campaign)
        {
            int includedTargets = 0;
            for (int j = 0; j < campaign.GeoTargets.Count; j++)
            {
                if (!campaign.GeoTargets[j].excluded)
                {
                    includedTargets++;
                }
            }

            return includedTargets;
        }

        private static bool IsTargetReportable(CampaignData campaign, GeoTarget target)
        {
            // An excluded location is kept away from the ads, so how broad it is does not matter.
            if (target.excluded)
            {
                return false;
            }
            // GeoMissingRule reports the all-countries target of an enabled campaign, so this rule defers to it.
            if (campaign.status == EntityStatus.Enabled
                && string.Equals(target.Name.Trim(), GeoMissingRule.AllCountriesAndTerritories, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            // A report that names a location without its kind is no data about how broad the target is.
            if (target.specificity == GeoSpecificity.Unknown)
            {
                return false;
            }
            if (target.specificity == GeoSpecificity.City || target.specificity == GeoSpecificity.Region)
            {
                return false;
            }

            return true;
        }
    }
}
