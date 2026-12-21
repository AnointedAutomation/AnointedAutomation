// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// A conversion action that measures a page view, a visit, the time on site or a scroll does not qualify for the
    /// program. It warns when such an action is filed in a category other than Other or is still counted in Conversions,
    /// and when a month's conversions are almost as many as its clicks, which usually means a non-qualifying action is
    /// counted. Each action is judged by its name and type only, never by the account category, so a qualifying action in
    /// any category passes.
    /// </summary>
    public sealed class ConversionNonQualifyingRule : AdGrantsRule
    {
        private readonly decimal _clickConversionRatioWarning;
        private readonly List<string> _terms;

        /// <summary>Creates the rule.</summary>
        /// <param name="nonQualifyingTerms">The words that mark an action as non-qualifying, compared in lowercase. Not null.</param>
        /// <param name="clickConversionRatioWarning">The ratio of conversions to clicks at or above which a month warns, from 0 to 1. The policy note suggests 0.9.</param>
        /// <exception cref="ArgumentNullException">A term list is null.</exception>
        /// <exception cref="ArgumentException">A term is blank, or the ratio is outside 0 to 1.</exception>
        public ConversionNonQualifyingRule(IReadOnlyList<string> nonQualifyingTerms, decimal clickConversionRatioWarning)
            : base(
                "conversion.non-qualifying",
                "Non-qualifying conversions are excluded",
                AdGrantSeverity.Warning,
                PolicySources.AccountManagement,
                FindingConfidence.Confirmed,
                "Page views, visits and time on site do not count as conversions for the program.",
                "Counting an action the program does not accept hides a month that really recorded no conversion.")
        {
            if (nonQualifyingTerms == null)
            {
                throw new ArgumentNullException(nameof(nonQualifyingTerms));
            }
            if (clickConversionRatioWarning < 0m || clickConversionRatioWarning > 1m)
            {
                throw new ArgumentException(
                    "A conversion to click ratio warning is 0 to 1.",
                    nameof(clickConversionRatioWarning));
            }

            _terms = new List<string>(nonQualifyingTerms.Count);
            for (int i = 0; i < nonQualifyingTerms.Count; i++)
            {
                string term = nonQualifyingTerms[i];
                if (string.IsNullOrWhiteSpace(term))
                {
                    throw new ArgumentException(
                        "A non-qualifying term list holds a term that is blank.",
                        nameof(nonQualifyingTerms));
                }

                _terms.Add(term.Trim().ToLowerInvariant());
            }

            _clickConversionRatioWarning = clickConversionRatioWarning;
        }

        /// <summary>The ratio of conversions to clicks at or above which a month warns.</summary>
        public decimal clickConversionRatioWarning { get { return _clickConversionRatioWarning; } }

        /// <summary>Reports every non-qualifying action and every month whose conversions nearly equal its clicks.</summary>
        /// <param name="snapshot">The exported account. Not null.</param>
        /// <returns>The findings, in export order: the actions, then the months.</returns>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        public override IReadOnlyList<AdGrantsFinding> Evaluate(AccountSnapshot snapshot)
        {
            RequireSnapshot(snapshot);
            List<AdGrantsFinding> findings = new List<AdGrantsFinding>();
            EvaluateConversionActions(snapshot, findings);
            EvaluateMonths(snapshot, findings);
            return findings.AsReadOnly();
        }

        private static string Clause(bool otherCategory, bool counted, string category)
        {
            if (!otherCategory && counted)
            {
                return "in category '" + category + "' and counted in Conversions";
            }
            if (!otherCategory)
            {
                return "in category '" + category + "'";
            }

            return "counted in Conversions";
        }

        private bool ContainsTerm(string text)
        {
            for (int i = 0; i < _terms.Count; i++)
            {
                if (text.IndexOf(_terms[i], StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private void EvaluateConversionAction(ConversionAction action, List<AdGrantsFinding> findings)
        {
            if (!action.isEnabled)
            {
                return;
            }

            string name = action.Name.ToLowerInvariant();
            string type = action.Type == null ? string.Empty : action.Type.ToLowerInvariant();
            if (!ContainsTerm(name) && !ContainsTerm(type))
            {
                return;
            }

            bool otherCategory = action.IsInOtherCategory;
            bool counted = action.includeInConversions;
            if (otherCategory && !counted)
            {
                return;
            }

            string clause = Clause(otherCategory, counted, action.Category);

            string message = "Conversion action '" + action.Name + "' looks like a non-qualifying metric and is "
                + clause + ". Set its category to Other and turn off Include in Conversions.";
            findings.Add(Finding(AdGrantSeverity.Warning, message, action.Name));
        }

        private void EvaluateConversionActions(AccountSnapshot snapshot, List<AdGrantsFinding> findings)
        {
            if (snapshot.ConversionActions == null)
            {
                return;
            }

            for (int i = 0; i < snapshot.ConversionActions.Count; i++)
            {
                EvaluateConversionAction(snapshot.ConversionActions[i], findings);
            }
        }

        private void EvaluateMonths(AccountSnapshot snapshot, List<AdGrantsFinding> findings)
        {
            for (int i = 0; i < snapshot.Months.Count; i++)
            {
                MonthlyPerformance month = snapshot.Months[i];
                if (!month.clicks.HasValue || month.clicks.Value <= 0)
                {
                    continue;
                }
                if (!month.conversions.HasValue)
                {
                    continue;
                }

                decimal ratio = month.conversions.Value / (decimal)month.clicks.Value;
                if (ratio < _clickConversionRatioWarning)
                {
                    continue;
                }

                string message = "In " + month.Month.ToString("MMMM yyyy", CultureInfo.InvariantCulture)
                    + " conversions (" + month.conversions.Value.ToString("0.##", CultureInfo.InvariantCulture)
                    + ") were " + (ratio * 100m).ToString("0.0", CultureInfo.InvariantCulture)
                    + "% of clicks (" + month.clicks.Value.ToString(CultureInfo.InvariantCulture)
                    + "), which usually means a non-qualifying action is counted. Review which conversion actions are"
                    + " counted and exclude page views or time-on-site style actions.";
                findings.Add(Finding(
                    AdGrantSeverity.Warning,
                    message,
                    month.Month.ToString("yyyy-MM", CultureInfo.InvariantCulture)));
            }
        }
    }
}
