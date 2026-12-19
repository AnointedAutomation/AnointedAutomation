// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AdGrantsCompliance.Rules;

namespace AnointedAutomation.AdGrantsCompliance
{
    /// <summary>
    /// Runs every Google Ad Grants policy rule over one exported account and returns the findings. The rule order is
    /// fixed (the monthly CTR warning, the consecutive CTR error, Quality Score, single-word keywords, geo-targeting,
    /// geo.missing, geo.broader-than-service-area, ad groups, ads, sitelinks, sitelinks.minimum, conversion tracking, an
    /// empty month, non-qualifying conversions), so two runs of the same snapshot give the same findings in the same
    /// order.
    /// </summary>
    public sealed class ComplianceLinter
    {
        private readonly AdGrantsRule[] _rules;

        /// <summary>Creates a linter.</summary>
        /// <param name="options">The settings. Not null; every value must be inside its range.</param>
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        /// <exception cref="ArgumentException">A setting is outside its range, or a term list is null.</exception>
        public ComplianceLinter(ComplianceOptions options)
        {
            TimeProvider clock = ValidateOptions(options);
            ValidateServiceArea(options);
            ValidateTermLists(options);

            _rules = new AdGrantsRule[]
            {
                new CtrMonthlyBelowFiveRule(),
                new CtrTwoConsecutiveMonthsRule(),
                new QualityScoreRule(options.qualityScoreThreshold),
                new SingleWordKeywordRule(options.BrandTerms, options.ApprovedMedicalTerms),
                new GeoTargetingRule(),
                new GeoMissingRule(),
                new GeoServiceAreaRule(options.ServiceAreaLocations),
                new AdGroupsPerCampaignRule(),
                new AdsPerAdGroupRule(options.requireTwoAdsPerAdGroup, options.treatRsaAsSatisfying),
                new SitelinkRule(options.minimumSitelinks),
                new SitelinksMinimumRule(options.SitelinksPerCampaign),
                new ConversionNoneRule(options.accountCreated),
                new ConversionZeroMonthRule(clock, options.accountCreated),
                new ConversionNonQualifyingRule(
                    options.NonQualifyingConversionTerms,
                    options.conversionClickRatioWarning),
            };
        }

        /// <summary>Every rule of the linter, in the order it runs them.</summary>
        public IReadOnlyList<AdGrantsRule> Rules { get { return Array.AsReadOnly(_rules); } }

        /// <summary>Runs every rule over a snapshot.</summary>
        /// <param name="snapshot">The exported account. Not null.</param>
        /// <returns>The report, with the findings in rule order then export order.</returns>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        public ComplianceReport Run(AccountSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            List<AdGrantsFinding> findings = new List<AdGrantsFinding>();
            for (int i = 0; i < _rules.Length; i++)
            {
                IReadOnlyList<AdGrantsFinding> ruleFindings = _rules[i].Evaluate(snapshot);
                for (int j = 0; j < ruleFindings.Count; j++)
                {
                    findings.Add(ruleFindings[j]);
                }
            }

            return new ComplianceReport(findings.AsReadOnly());
        }

        private static TimeProvider ValidateOptions(ComplianceOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            TimeProvider? clock = options.clock;
            if (clock == null)
            {
                throw new ArgumentException("The clock is not null.", nameof(options));
            }
            if (options.conversionClickRatioWarning < 0m || options.conversionClickRatioWarning > 1m)
            {
                throw new ArgumentException("The conversion to click ratio warning is 0 to 1.", nameof(options));
            }
            if (options.accountCreated.HasValue && options.accountCreated.Value == default)
            {
                throw new ArgumentException("The account creation date is a real date.", nameof(options));
            }

            return clock;
        }

        private static void ValidateServiceArea(ComplianceOptions options)
        {
            if (options.ServiceAreaLocations == null)
            {
                throw new ArgumentException("The service area location list is not null.", nameof(options));
            }
            for (int i = 0; i < options.ServiceAreaLocations.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(options.ServiceAreaLocations[i]))
                {
                    throw new ArgumentException("A service area location is not blank.", nameof(options));
                }
            }
        }

        private static void ValidateTermLists(ComplianceOptions options)
        {
            if (options.BrandTerms == null)
            {
                throw new ArgumentException("The brand term list is not null.", nameof(options));
            }
            if (options.ApprovedMedicalTerms == null)
            {
                throw new ArgumentException("The approved medical term list is not null.", nameof(options));
            }
            if (options.NonQualifyingConversionTerms == null)
            {
                throw new ArgumentException("The non-qualifying conversion term list is not null.", nameof(options));
            }
        }
    }
}
