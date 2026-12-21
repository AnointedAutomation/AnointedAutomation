// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// An enabled ad group should hold at least two enabled ads. The compliance guide text verified 2026-12-09 does not
    /// list this minimum, and older program guidance asked for it, so the rule is a warning and is marked unconfirmed. A
    /// group with one enabled responsive search ad is satisfied when the option is on, which is the default. Only a
    /// campaign, ad group and ad the export reports as enabled are counted, and a Smart or Performance Max campaign is
    /// not checked.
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
                FindingConfidence.Unconfirmed,
                "Older program guidance asked for at least 2 ads per ad group; the guide text verified 2026-12-09 does not list this minimum.",
                "A second ad lets Google show the message that works better, and a group with one ad has nothing to compare.")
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
                AddCampaignFindings(snapshot.Campaigns[i], verifiedOn, findings);
            }

            return findings.AsReadOnly();
        }

        private void AddAdGroupFindings(CampaignData campaign, AdGroupData adGroup, string verifiedOn, List<AdGrantsFinding> findings)
        {
            if (!adGroup.isEnabled)
            {
                return;
            }

            int enabled = adGroup.EnabledAdCount();
            if (enabled >= 2)
            {
                return;
            }
            if (_treatRsaAsSatisfying && adGroup.HasEnabledResponsiveSearchAd)
            {
                return;
            }

            string subject = campaign.Name + " / " + adGroup.Name;
            string message = "Ad group '" + subject + "' has "
                + enabled.ToString(CultureInfo.InvariantCulture)
                + " enabled ad(s). Older program guidance asked for at least 2; the compliance guide text verified "
                + verifiedOn + " does not list it, so treat this as a risk, not a confirmed violation. Add a second"
                + " ad, or a responsive search ad.";
            findings.Add(Finding(AdGrantSeverity.Warning, message, subject));
        }

        private void AddCampaignFindings(CampaignData campaign, string verifiedOn, List<AdGrantsFinding> findings)
        {
            if (!campaign.isEnabled)
            {
                return;
            }
            if (campaign.type == CampaignType.Smart || campaign.type == CampaignType.PerformanceMax)
            {
                return;
            }

            for (int j = 0; j < campaign.AdGroups.Count; j++)
            {
                AddAdGroupFindings(campaign, campaign.AdGroups[j], verifiedOn, findings);
            }
        }
    }
}
