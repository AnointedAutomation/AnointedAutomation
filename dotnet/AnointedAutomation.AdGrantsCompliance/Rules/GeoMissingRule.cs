// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// An enabled campaign needs specific location targeting: at least one location that is targeted rather than
    /// excluded, and no target of <c>All countries and territories</c>. A campaign with no target, or with one target
    /// that covers every country, does not meet the account management policy's "proper location settings".
    /// </summary>
    public sealed class GeoMissingRule : AdGrantsRule
    {
        /// <summary>The export row a campaign gets when it targets every country.</summary>
        public const string AllCountriesAndTerritories = "All countries and territories";

        /// <summary>The fix the finding names.</summary>
        public const string Fix =
            "In Google Ads, open the campaign's Locations settings and target only the areas where people can use your services.";

        /// <summary>Creates the rule.</summary>
        public GeoMissingRule()
            : base(
                "geo.missing",
                "Every campaign has specific location targeting",
                AdGrantSeverity.Error,
                PolicySources.AccountManagement,
                FindingConfidence.Confirmed,
                "Each enabled campaign targets specific locations and does not target every country.",
                "Ads shown where nobody can use the service spend the grant without results.")
        {
        }

        /// <summary>Reports an enabled campaign with no targeted location or with an all-countries target.</summary>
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
                if (campaign.status != EntityStatus.Enabled)
                {
                    continue;
                }

                int targeted = 0;
                bool allCountries = false;
                for (int j = 0; j < campaign.GeoTargets.Count; j++)
                {
                    GeoTarget target = campaign.GeoTargets[j];
                    if (target.excluded)
                    {
                        continue;
                    }

                    targeted++;
                    if (string.Equals(target.Name.Trim(), AllCountriesAndTerritories, StringComparison.OrdinalIgnoreCase))
                    {
                        allCountries = true;
                    }
                }

                string reason;
                if (targeted == 0)
                {
                    reason = "no targeted locations";
                }
                else if (allCountries)
                {
                    reason = "targets all countries and territories";
                }
                else
                {
                    continue;
                }

                string message = "Campaign '" + campaign.Name + "' has no specific location targeting (" + reason + ")."
                    + " Fix: " + Fix;
                findings.Add(Finding(AdGrantSeverity.Error, message, campaign.Name));
            }

            return findings.AsReadOnly();
        }
    }
}
