// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.AdGrantsCompliance
{
    /// <summary>
    /// The settings a compliance run uses. The defaults are the policy values; a rule whose wording the policy pages do
    /// not fully confirm can be tuned or switched off here. The linter rejects a value outside its range when it is
    /// created, so a run never starts with a setting it cannot use.
    /// </summary>
    public sealed class ComplianceOptions
    {
        /// <summary>Creates the default options: 5 percent CTR, Quality Score 2, two sitelinks, two ads, and no extra terms.</summary>
        public ComplianceOptions()
        {
        }

        /// <summary>The monthly account CTR floor in percent, from 0 to 100. The policy value is 5.</summary>
        public decimal minimumCtrPercent { get; set; } = 5m;

        /// <summary>The highest Quality Score the quality score rule reports, from 1 to 10. The policy default is 2.</summary>
        public int qualityScoreThreshold { get; set; } = 2;

        /// <summary>The least number of sitelink assets, not negative. The policy value is 2.</summary>
        public int minimumSitelinks { get; set; } = 2;

        /// <summary>True to report an ad group with fewer than two enabled ads.</summary>
        public bool requireTwoAdsPerAdGroup { get; set; } = true;

        /// <summary>
        /// True to treat one enabled responsive search ad as satisfying the two ads rule. Older program guidance asked
        /// for two ads; the compliance guide text does not list the minimum, so the rule is a warning.
        /// </summary>
        public bool treatRsaAsSatisfying { get; set; } = true;

        /// <summary>The organization's own brand terms, allowed as single-word keywords.</summary>
        public System.Collections.Generic.IReadOnlyList<string> BrandTerms { get; set; } = Array.Empty<string>();

        /// <summary>Approved medical condition terms, allowed as single-word keywords.</summary>
        public System.Collections.Generic.IReadOnlyList<string> ApprovedMedicalTerms { get; set; } = Array.Empty<string>();
    }
}
