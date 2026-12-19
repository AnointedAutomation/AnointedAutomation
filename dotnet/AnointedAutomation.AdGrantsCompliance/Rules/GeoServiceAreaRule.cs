// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// The locations an enabled campaign targets must be inside the service area the organization declares. When no
    /// service area is declared the rule judges nothing: it gives one <see cref="AdGrantSeverity.Info"/> finding that
    /// says so, because a service area is never invented. A location that is excluded from a campaign is not a target,
    /// so it is never judged.
    /// </summary>
    public sealed class GeoServiceAreaRule : AdGrantsRule
    {
        /// <summary>The fix the finding names.</summary>
        public const string Fix = "Remove the location or add it to ServiceAreaLocations if you serve it.";

        /// <summary>The message of the one Info finding the rule gives when no service area is declared.</summary>
        public const string SkipMessage =
            "Skipped: no ServiceAreaLocations were declared, so targeting breadth was not judged.";

        private readonly IReadOnlyList<string> _serviceAreaLocations;

        /// <summary>Creates the rule.</summary>
        /// <param name="ServiceAreaLocations">The places the organization serves, trimmed and compared without case. Not null; no entry is blank.</param>
        /// <exception cref="ArgumentNullException">The list is null.</exception>
        /// <exception cref="ArgumentException">An entry is null or blank.</exception>
        public GeoServiceAreaRule(IReadOnlyList<string> ServiceAreaLocations)
            : base(
                "geo.broader-than-service-area",
                "Location targeting stays within the service area",
                AdGrantSeverity.Warning,
                PolicySources.AccountManagement,
                FindingConfidence.Confirmed,
                "Each targeted location of an enabled campaign is inside the service area the organization declares.",
                "Ads outside the community the organization serves spend the grant on people it cannot help.")
        {
            if (ServiceAreaLocations == null)
            {
                throw new ArgumentNullException(nameof(ServiceAreaLocations));
            }

            List<string> places = new List<string>(ServiceAreaLocations.Count);
            for (int i = 0; i < ServiceAreaLocations.Count; i++)
            {
                string place = ServiceAreaLocations[i];
                if (string.IsNullOrWhiteSpace(place))
                {
                    throw new ArgumentException("A service area location is not blank.", nameof(ServiceAreaLocations));
                }

                places.Add(place.Trim());
            }

            _serviceAreaLocations = places.AsReadOnly();
        }

        /// <summary>The places the organization serves, as the rule holds them.</summary>
        public IReadOnlyList<string> ServiceAreaLocations { get { return _serviceAreaLocations; } }

        /// <summary>Reports each targeted location of an enabled campaign that is outside the declared service area.</summary>
        /// <param name="snapshot">The exported account. Not null.</param>
        /// <returns>One Info finding when no service area is declared, else one warning per location, in export order.</returns>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        public override IReadOnlyList<AdGrantsFinding> Evaluate(AccountSnapshot snapshot)
        {
            RequireSnapshot(snapshot);
            List<AdGrantsFinding> findings = new List<AdGrantsFinding>();
            if (_serviceAreaLocations.Count == 0)
            {
                findings.Add(Finding(AdGrantSeverity.Info, SkipMessage, null));
                return findings.AsReadOnly();
            }

            for (int i = 0; i < snapshot.Campaigns.Count; i++)
            {
                CampaignData campaign = snapshot.Campaigns[i];
                if (campaign.status != EntityStatus.Enabled)
                {
                    continue;
                }

                for (int j = 0; j < campaign.GeoTargets.Count; j++)
                {
                    GeoTarget target = campaign.GeoTargets[j];
                    if (target.excluded)
                    {
                        continue;
                    }
                    if (IsInsideServiceArea(target.Name))
                    {
                        continue;
                    }

                    string message = "Campaign '" + campaign.Name + "' targets '" + target.Name
                        + "', which is not in your declared service area. Fix: " + Fix;
                    findings.Add(Finding(AdGrantSeverity.Warning, message, campaign.Name + " / " + target.Name));
                }
            }

            return findings.AsReadOnly();
        }

        private bool IsInsideServiceArea(string location)
        {
            string trimmed = location.Trim();
            for (int i = 0; i < _serviceAreaLocations.Count; i++)
            {
                if (string.Equals(_serviceAreaLocations[i], trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
