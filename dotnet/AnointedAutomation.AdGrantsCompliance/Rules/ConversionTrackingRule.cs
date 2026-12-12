// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// The account must track conversions, record them in the <c>Other</c> category, and log at least one conversion each
    /// month. Missing tracking or a category that does not qualify is an error; a month without a conversion is a
    /// warning.
    /// </summary>
    public sealed class ConversionTrackingRule : AdGrantsRule
    {
        /// <summary>Creates the rule.</summary>
        public ConversionTrackingRule()
            : base(
                "conversion-tracking",
                "Conversion tracking is set up and records at least one conversion each month",
                AdGrantSeverity.Error,
                PolicySources.ComplianceGuide,
                FindingConfidence.Confirmed,
                "Conversion tracking is on, counts the Other category, and records at least 1 conversion each month.",
                "The program asks for measurable results, and a month with no conversion is the first sign the account is not working.")
        {
        }

        /// <summary>Reports missing tracking, the wrong category, and a month without a conversion.</summary>
        /// <param name="snapshot">The exported account. Not null.</param>
        /// <returns>The findings, tracking first, then one per empty month.</returns>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        public override IReadOnlyList<AdGrantsFinding> Evaluate(AccountSnapshot snapshot)
        {
            RequireSnapshot(snapshot);
            List<AdGrantsFinding> findings = new List<AdGrantsFinding>();
            if (!snapshot.Conversion.trackingEnabled)
            {
                string message = "The account has no conversion tracking. Set it up, and count at least one conversion"
                    + " each month.";
                findings.Add(Finding(AdGrantSeverity.Error, message, null));
            }

            if (snapshot.Conversion.metricCategory != ConversionCategory.Other)
            {
                string message = "The conversion action is not in the Other category. Set non-qualifying conversion"
                    + " metrics to Other so they count for the program.";
                findings.Add(Finding(AdGrantSeverity.Error, message, null));
            }

            for (int i = 0; i < snapshot.Months.Count; i++)
            {
                MonthlyPerformance month = snapshot.Months[i];
                // A month the export has no conversions for is no data, so it is not an empty month.
                if (!month.conversions.HasValue || month.conversions.Value > 0)
                {
                    continue;
                }

                string label = month.Month.ToString("yyyy-MM", CultureInfo.InvariantCulture);
                string message = "The account recorded no conversion in " + label + ". Ad Grants needs at least one"
                    + " conversion a month.";
                findings.Add(Finding(AdGrantSeverity.Warning, message, label));
            }

            return findings.AsReadOnly();
        }
    }
}
