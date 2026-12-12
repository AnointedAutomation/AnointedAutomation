// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// An enabled ad group should hold at least two enabled ads. The compliance guide text verified 2026-12-09 does not
    /// list this minimum, and older program guidance asked for it, so the rule is a warning and is marked unconfirmed. A
    /// group with one enabled responsive search ad is satisfied when the option is on, which is the default. A paused or
    /// removed campaign, ad group or ad does not count, and a Smart or Performance Max campaign is not checked.
    /// </summary>
    public sealed class AdsPerAdGroupRule : AdGrantsRule
    {
        private readonly bool _required;
        private readonly bool _treatRsaAsSatisfying;

        /// <summary>Creates the rule.</summary>
        /// <param name="required">True to report an ad group with fewer than two enabled ads.</param>
        /// <param name="treatRsaAsSatisfying">True to treat one enabled responsive search ad as satisfying the rule.</param>
        public AdsPerAdGroupRule(bool required, bool treatRsaAsSatisfying)
            : base(
                "structure.ads-per-ad-group",
                "At least 2 ads per ad group",
                AdGrantSeverity.Warning,
                PolicySources.ComplianceGuide,
                FindingConfidence.Unconfirmed)
        {
            _required = required;
            _treatRsaAsSatisfying = treatRsaAsSatisfying;
        }

        /// <summary>True when the rule reports an ad group with fewer than two enabled ads.</summary>
        public bool required { get { return _required; } }

        /// <summary>True when one enabled responsive search ad satisfies the rule.</summary>
        public bool treatRsaAsSatisfying { get { return _treatRsaAsSatisfying; } }

        /// <summary>Reports every enabled ad group with fewer than two enabled ads.</summary>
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

            string verifiedOn = PolicySources.VerifiedOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            for (int i = 0; i < snapshot.Campaigns.Count; i++)
            {
                CampaignData campaign = snapshot.Campaigns[i];
                if (!IsActive(campaign.status))
                {
                    continue;
                }
                if (campaign.type == CampaignType.Smart || campaign.type == CampaignType.PerformanceMax)
                {
                    continue;
                }

                for (int j = 0; j < campaign.AdGroups.Count; j++)
                {
                    AdGroupData adGroup = campaign.AdGroups[j];
                    if (!IsActive(adGroup.status))
                    {
                        continue;
                    }

                    int enabled = 0;
                    bool hasResponsiveSearchAd = false;
                    for (int k = 0; k < adGroup.Ads.Count; k++)
                    {
                        AdData ad = adGroup.Ads[k];
                        if (ad.status == AdStatus.Paused || ad.status == AdStatus.Removed)
                        {
                            continue;
                        }

                        enabled++;
                        if (ad.type == AdType.ResponsiveSearch)
                        {
                            hasResponsiveSearchAd = true;
                        }
                    }

                    if (enabled >= 2)
                    {
                        continue;
                    }
                    if (_treatRsaAsSatisfying && hasResponsiveSearchAd)
                    {
                        continue;
                    }

                    string subject = campaign.Name + " / " + adGroup.Name;
                    string message = "Ad group '" + subject + "' has "
                        + enabled.ToString(CultureInfo.InvariantCulture)
                        + " enabled ad(s). Older program guidance asked for at least 2; the compliance guide text verified "
                        + verifiedOn + " does not list it, so treat this as a risk, not a confirmed violation. Add a second"
                        + " ad, or a responsive search ad.";
                    findings.Add(Finding(AdGrantSeverity.Warning, message, subject));
                }
            }

            return findings.AsReadOnly();
        }

        /// <summary>True when the entity can serve; a paused or removed one does not count, and an unknown status counts.</summary>
        /// <param name="status">The served state from the export.</param>
        /// <returns>True when the entity is not paused or removed.</returns>
        private static bool IsActive(EntityStatus status)
        {
            return status != EntityStatus.Paused && status != EntityStatus.Removed;
        }
    }
}
