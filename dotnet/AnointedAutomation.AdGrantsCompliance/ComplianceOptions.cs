// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.AdGrantsCompliance.Rules;

namespace AnointedAutomation.AdGrantsCompliance
{
    /// <summary>
    /// The settings a compliance run uses. The defaults are the policy values; a rule whose wording the policy pages do
    /// not fully confirm can be tuned or switched off here. The linter rejects a value outside its range when it is
    /// created, so a run never starts with a setting it cannot use.
    /// </summary>
    public sealed class ComplianceOptions
    {
        /// <summary>Creates the default options: Quality Score 2, two sitelinks, two ads, and no extra terms.</summary>
        public ComplianceOptions()
        {
        }

        /// <summary>
        /// The date the account was created, or null when the run does not know it. An unknown date applies the
        /// strictest conversion rule, and the report says so; a date before 2018-01-01 lowers a conversion error to a
        /// warning, because the policy then requires tracking only for conversion-based Smart Bidding.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public DateOnly? accountCreated { get; set; }

        /// <summary>Approved medical condition terms, allowed as single-word keywords.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public System.Collections.Generic.IReadOnlyList<string> ApprovedMedicalTerms { get; set; } = Array.Empty<string>();

        /// <summary>The organization's own brand terms, allowed as single-word keywords.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public System.Collections.Generic.IReadOnlyList<string> BrandTerms { get; set; } = Array.Empty<string>();

        /// <summary>
        /// The clock that names the current month, so a partial month is only a warning. It is null until the caller
        /// supplies one; there is no default clock, and the linter refuses a run that has none.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public TimeProvider? clock { get; set; }

        /// <summary>
        /// The ratio of conversions to clicks at or above which a month warns, from 0 to 1, because conversions that
        /// nearly equal clicks usually mean a non-qualifying action is counted. The default is 0.9.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        public decimal conversionClickRatioWarning { get; set; } = 0.9m;

        /// <summary>The least number of sitelink assets, not negative. The policy value is 2.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int minimumSitelinks { get; set; } = 2;

        /// <summary>
        /// The words that mark a conversion action as a non-qualifying metric, compared in lowercase against the name
        /// and type of the action. The default list names page views, visits, the time on site and scroll; replace it
        /// when the evidence needs more or fewer terms.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        public System.Collections.Generic.IReadOnlyList<string> NonQualifyingConversionTerms { get; set; } =
            NonQualifyingMetrics.Words;

        /// <summary>The highest Quality Score the quality score rule reports, from 1 to 10. The policy default is 2.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int qualityScoreThreshold { get; set; } = 2;

        /// <summary>True to report an ad group with fewer than two enabled ads.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool requireTwoAdsPerAdGroup { get; set; } = true;

        /// <summary>
        /// The places the organization serves, compared without case and with the ends trimmed. Empty means no service
        /// area is declared, so the broadness rule judges nothing and says so in one Info finding.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public System.Collections.Generic.IReadOnlyList<string> ServiceAreaLocations { get; set; } = Array.Empty<string>();

        /// <summary>True to judge each enabled campaign on its own sitelink assets plus the account level ones.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool SitelinksPerCampaign { get; set; }

        /// <summary>
        /// True to treat one enabled responsive search ad as satisfying the two ads rule. Older program guidance asked
        /// for two ads; the compliance guide text does not list the minimum, so the rule is a warning.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public bool treatRsaAsSatisfying { get; set; } = true;
    }
}
