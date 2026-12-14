// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// The account must count at least one enabled conversion action in Conversions. An account the policy covers reports
    /// an error; an account created before 2018-01-01 reports a warning, because the policy only requires tracking for
    /// it when it uses conversion-based Smart Bidding, which this kit does not read. When the run does not know the
    /// creation date, the strict rule applies and an info finding says so.
    /// </summary>
    public sealed class ConversionNoneRule : AdGrantsRule
    {
        private readonly DateOnly? _accountCreated;

        /// <summary>Creates the rule.</summary>
        /// <param name="accountCreated">The date the account was created, or null when the run does not know it.</param>
        public ConversionNoneRule(DateOnly? accountCreated)
            : base(
                "conversion.none",
                "Conversion tracking is set up",
                AdGrantSeverity.Error,
                PolicySources.AccountManagement,
                FindingConfidence.Confirmed,
                "Conversion tracking is on, and an enabled conversion action is counted in Conversions.",
                "The program asks for measurable results, and an account that tracks no conversion cannot show any.")
        {
            _accountCreated = accountCreated;
        }

        /// <summary>The date the account was created, or null when the run does not know it.</summary>
        public DateOnly? accountCreated { get { return _accountCreated; } }

        /// <summary>Reports an account with no enabled conversion action counted in Conversions.</summary>
        /// <param name="snapshot">The exported account. Not null.</param>
        /// <returns>The findings: the info note about an unknown creation date, then the missing action.</returns>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        public override IReadOnlyList<AdGrantsFinding> Evaluate(AccountSnapshot snapshot)
        {
            RequireSnapshot(snapshot);
            List<AdGrantsFinding> findings = new List<AdGrantsFinding>();
            if (!CountedAction(snapshot))
            {
                if (!_accountCreated.HasValue)
                {
                    findings.Add(Finding(
                        AdGrantSeverity.Info,
                        "AccountCreated was not given, so the strictest conversion rule was applied (accounts created"
                            + " on or after 2018-01-01 must track conversions).",
                        null));
                }

                string message = "No enabled conversion action is counted in Conversions. Set up at least one qualifying"
                    + " conversion action (for example a donation, sign-up or contact form submission) with Include in"
                    + " Conversions on."
                    + ConversionAge.SuffixFor(_accountCreated);
                findings.Add(Finding(ConversionAge.Strict(AdGrantSeverity.Error, _accountCreated), message, null));
            }

            return findings.AsReadOnly();
        }

        private static bool CountedAction(AccountSnapshot snapshot)
        {
            if (!snapshot.Conversion.trackingEnabled)
            {
                return false;
            }

            // A snapshot built without the conversion action report says tracking is on but names no action, so the
            // account is not called untracked on data it does not carry.
            if (snapshot.ConversionActions == null)
            {
                return true;
            }

            for (int i = 0; i < snapshot.ConversionActions.Count; i++)
            {
                ConversionAction action = snapshot.ConversionActions[i];
                if (action.isEnabled && action.includeInConversions)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
