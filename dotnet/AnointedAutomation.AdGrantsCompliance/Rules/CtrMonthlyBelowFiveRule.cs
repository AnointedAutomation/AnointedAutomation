// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// The account click-through rate must be at least 5 percent each month. A month under the line is a warning, and
    /// the account is exempt when every campaign is a Smart campaign, because the policy applies the 5 percent rule to
    /// accounts that are not exclusively on Smart campaigns.
    /// </summary>
    public sealed class CtrMonthlyBelowFiveRule : AdGrantsRule
    {
        /// <summary>The published policy floor as a ratio: 5 percent.</summary>
        public const decimal MinimumCtr = 0.05m;

        /// <summary>Creates the rule.</summary>
        public CtrMonthlyBelowFiveRule()
            : base(
                "ctr.monthly-below-5",
                "Account CTR at least 5% each month",
                AdGrantSeverity.Warning,
                PolicySources.AccountManagement,
                FindingConfidence.Confirmed,
                "The account keeps a click-through rate of at least 5 percent each month.",
                "A month below 5 percent is the first miss toward losing the grant, so the rate is the first number the program checks.")
        {
        }

        /// <summary>Reports every month whose account CTR is under 5 percent, or the exemption of a Smart only account.</summary>
        /// <param name="snapshot">The exported account. Not null.</param>
        /// <returns>One warning per month, or one Info finding for a Smart only account.</returns>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        public override IReadOnlyList<AdGrantsFinding> Evaluate(AccountSnapshot snapshot)
        {
            RequireSnapshot(snapshot);
            List<AdGrantsFinding> findings = new List<AdGrantsFinding>();
            if (AccountCtr.IsSmartOnly(snapshot))
            {
                findings.Add(Finding(
                    AdGrantSeverity.Info,
                    "Exempt: every enabled campaign is a Smart campaign; the 5% CTR rule applies to accounts not"
                        + " exclusively on Smart campaigns.",
                    null));
                return findings.AsReadOnly();
            }

            string fix = AccountCtr.LowCtrKeywordFix(snapshot);
            IReadOnlyList<MonthlyPerformance> months = AccountCtr.MonthsWithData(snapshot);
            for (int i = 0; i < months.Count; i++)
            {
                MonthlyPerformance month = months[i];
                decimal ctr = AccountCtr.Ctr(month);
                if (ctr >= MinimumCtr)
                {
                    continue;
                }

                string message = "Account CTR in " + AccountCtr.MonthName(month.Month) + " was " + AccountCtr.Percent(ctr)
                    + "% (policy minimum 5%). " + AccountCtr.FixBlock(fix);
                findings.Add(Finding(
                    AdGrantSeverity.Warning,
                    message,
                    month.Month.ToString("yyyy-MM", CultureInfo.InvariantCulture)));
            }

            return findings.AsReadOnly();
        }
    }
}
