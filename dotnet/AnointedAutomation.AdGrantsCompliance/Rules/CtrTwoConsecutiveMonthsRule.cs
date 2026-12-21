// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// Two calendar months in a row under 5 percent account CTR can deactivate the grant, so each such pair is an error
    /// that names both months. A month without data is not a miss and it breaks the run.
    /// </summary>
    public sealed class CtrTwoConsecutiveMonthsRule : AdGrantsRule
    {
        /// <summary>Creates the rule.</summary>
        public CtrTwoConsecutiveMonthsRule()
            : base(
                "ctr.two-consecutive-months",
                "No two consecutive months under 5% CTR",
                AdGrantSeverity.Error,
                PolicySources.AccountManagement,
                FindingConfidence.Confirmed,
                "The account must not fall below 5 percent click-through rate in two calendar months in a row.",
                "Two consecutive months below 5 percent can deactivate the account.")
        {
        }

        /// <summary>Reports each pair of consecutive calendar months that both sit under 5 percent.</summary>
        /// <param name="snapshot">The exported account. Not null.</param>
        /// <returns>One error per pair, or none when no two neighbours miss.</returns>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        public override IReadOnlyList<AdGrantsFinding> Evaluate(AccountSnapshot snapshot)
        {
            RequireSnapshot(snapshot);
            List<AdGrantsFinding> findings = new List<AdGrantsFinding>();
            if (AccountCtr.IsSmartOnly(snapshot))
            {
                return findings.AsReadOnly();
            }

            string fix = AccountCtr.LowCtrKeywordFix(snapshot);
            IReadOnlyList<MonthlyPerformance> months = AccountCtr.MonthsWithData(snapshot);
            for (int i = 1; i < months.Count; i++)
            {
                MonthlyPerformance first = months[i - 1];
                MonthlyPerformance second = months[i];
                if (first.Month.AddMonths(1) != second.Month)
                {
                    continue;
                }

                decimal firstCtr = AccountCtr.Ctr(first);
                decimal secondCtr = AccountCtr.Ctr(second);
                if (firstCtr >= CtrMonthlyBelowFiveRule.MinimumCtr || secondCtr >= CtrMonthlyBelowFiveRule.MinimumCtr)
                {
                    continue;
                }

                string message = "Account CTR was under 5% in both " + AccountCtr.MonthName(first.Month) + " ("
                    + AccountCtr.Percent(firstCtr) + "%) and " + AccountCtr.MonthName(second.Month) + " ("
                    + AccountCtr.Percent(secondCtr) + "%); two consecutive months can deactivate the grant. "
                    + AccountCtr.FixBlock(fix);
                findings.Add(Finding(
                    AdGrantSeverity.Error,
                    message,
                    second.Month.ToString("yyyy-MM", CultureInfo.InvariantCulture)));
            }

            return findings.AsReadOnly();
        }
    }
}
