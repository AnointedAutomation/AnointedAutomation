// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// The account click-through rate must be at least 5 percent each month. A single month under the line is a
    /// warning; two months in a row under it is an error, because an account is deactivated after two consecutive
    /// months below 5 percent. A month with no impressions has a CTR of zero and counts as a miss.
    /// </summary>
    public sealed class AccountCtrRule : AdGrantsRule
    {
        private readonly decimal _minimumCtrPercent;

        /// <summary>Creates the rule.</summary>
        /// <param name="minimumCtrPercent">The monthly CTR floor in percent, from 0 to 100. The policy value is 5.</param>
        /// <exception cref="ArgumentException">The floor is outside 0 to 100.</exception>
        public AccountCtrRule(decimal minimumCtrPercent)
            : base(
                "account-ctr",
                "The account click-through rate is at least 5 percent each month",
                AdGrantSeverity.Warning,
                PolicySources.AccountManagement,
                FindingConfidence.Confirmed,
                "The account keeps a click-through rate of at least 5 percent each month.",
                "A second month below the line can deactivate the account, so the rate is the first number the program checks.")
        {
            if (minimumCtrPercent < 0m || minimumCtrPercent > 100m)
            {
                throw new ArgumentException("A CTR floor is 0 to 100 percent.", nameof(minimumCtrPercent));
            }

            _minimumCtrPercent = minimumCtrPercent;
        }

        /// <summary>The monthly CTR floor in percent.</summary>
        public decimal minimumCtrPercent { get { return _minimumCtrPercent; } }

        /// <summary>Reports each month below the floor, and the run of two in a row as an error.</summary>
        /// <param name="snapshot">The exported account. Not null.</param>
        /// <returns>One finding per month under the floor.</returns>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        public override IReadOnlyList<AdGrantsFinding> Evaluate(AccountSnapshot snapshot)
        {
            RequireSnapshot(snapshot);
            List<AdGrantsFinding> findings = new List<AdGrantsFinding>();
            bool previousBelow = false;
            bool hasPrevious = false;
            DateOnly previousMonth = default;
            for (int i = 0; i < snapshot.Months.Count; i++)
            {
                MonthlyPerformance month = snapshot.Months[i];
                string label = month.Month.ToString("yyyy-MM", CultureInfo.InvariantCulture);
                // A month the export has no impressions or no clicks for is no data, so it is never a miss.
                if (!month.ClickThroughRatePercent.HasValue)
                {
                    previousMonth = month.Month;
                    hasPrevious = true;
                    previousBelow = false;
                    continue;
                }

                decimal rate = month.ClickThroughRatePercent.Value;
                bool below = rate < _minimumCtrPercent;
                // Two months in a row means the calendar month before this one, so a gap in the export never counts.
                bool consecutive = below && previousBelow && hasPrevious && previousMonth.AddMonths(1) == month.Month;
                previousMonth = month.Month;
                hasPrevious = true;
                previousBelow = below;
                if (!below)
                {
                    continue;
                }

                string message = "The account CTR for " + label + " is "
                    + rate.ToString("0.00", CultureInfo.InvariantCulture)
                    + " percent, below " + _minimumCtrPercent.ToString("0.##", CultureInfo.InvariantCulture)
                    + " percent.";
                if (consecutive)
                {
                    message = message
                        + " Two months in a row below the line can deactivate the account; raise the ad relevance and"
                        + " pause the keywords with a low click-through rate now.";
                    findings.Add(Finding(AdGrantSeverity.Error, message, label));
                }
                else
                {
                    message = message + " A second month in a row below the line can deactivate the account.";
                    findings.Add(Finding(AdGrantSeverity.Warning, message, label));
                }
            }

            return findings.AsReadOnly();
        }
    }
}
