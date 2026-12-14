// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// The account must record at least one conversion each month. A finished month with none is an error, and the
    /// current month is a warning because it is not over yet. A month the export gives no conversions for is no data and
    /// is not reported. An account created before 2018-01-01 gets a warning with the Smart Bidding note, and the clock
    /// comes from the caller so the same snapshot and the same clock always give the same report.
    /// </summary>
    public sealed class ConversionZeroMonthRule : AdGrantsRule
    {
        private readonly TimeProvider _clock;
        private readonly DateOnly? _accountCreated;

        /// <summary>Creates the rule.</summary>
        /// <param name="clock">The clock that names the current month. Not null.</param>
        /// <param name="accountCreated">The date the account was created, or null when the run does not know it.</param>
        /// <exception cref="ArgumentNullException">The clock is null.</exception>
        public ConversionZeroMonthRule(TimeProvider clock, DateOnly? accountCreated)
            : base(
                "conversion.zero-month",
                "At least 1 conversion every month",
                AdGrantSeverity.Error,
                PolicySources.AccountManagement,
                FindingConfidence.Confirmed,
                "The account records at least 1 conversion each month.",
                "A month with no conversion is the first sign the account is not working toward the program's goals.")
        {
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }

            _clock = clock;
            _accountCreated = accountCreated;
        }

        /// <summary>The date the account was created, or null when the run does not know it.</summary>
        public DateOnly? accountCreated { get { return _accountCreated; } }

        /// <summary>Reports every month with no conversion, naming the month.</summary>
        /// <param name="snapshot">The exported account. Not null.</param>
        /// <returns>One finding per month with zero conversions.</returns>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        public override IReadOnlyList<AdGrantsFinding> Evaluate(AccountSnapshot snapshot)
        {
            RequireSnapshot(snapshot);
            DateOnly today = DateOnly.FromDateTime(_clock.GetUtcNow().UtcDateTime);
            DateOnly currentMonth = new DateOnly(today.Year, today.Month, 1);
            List<AdGrantsFinding> findings = new List<AdGrantsFinding>();
            for (int i = 0; i < snapshot.Months.Count; i++)
            {
                MonthlyPerformance month = snapshot.Months[i];
                // A month the export gives no conversions for is no data, so it is never an empty month.
                if (!month.conversions.HasValue || month.conversions.Value > 0m)
                {
                    continue;
                }

                bool partial = month.Month == currentMonth;
                string message = month.Month.ToString("MMMM yyyy", CultureInfo.InvariantCulture)
                    + " recorded 0 conversions; the policy requires at least 1 per month.";
                if (partial)
                {
                    message = message + " This month is not over yet.";
                }

                message = message
                    + " Check that the conversion tag fires and that the action is counted in Conversions."
                    + ConversionAge.SuffixFor(_accountCreated);
                AdGrantSeverity severity = AdGrantSeverity.Warning;
                if (!partial)
                {
                    severity = ConversionAge.Strict(AdGrantSeverity.Error, _accountCreated);
                }

                findings.Add(Finding(severity, message, month.Month.ToString("yyyy-MM", CultureInfo.InvariantCulture)));
            }

            return findings.AsReadOnly();
        }
    }
}
