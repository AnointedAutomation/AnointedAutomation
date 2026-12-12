// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// How the account's creation date changes a conversion finding. The account management policy requires conversion
    /// tracking for an account created on or after 2018-01-01, or for any account that uses conversion-based Smart
    /// Bidding. The bidding strategy is out of scope, so an older account without it is reported as a warning, and the
    /// message says why.
    /// </summary>
    internal static class ConversionAge
    {
        /// <summary>The first creation date for which the policy requires conversion tracking.</summary>
        internal static readonly DateOnly TrackingRequiredFrom = new DateOnly(2018, 1, 1);

        /// <summary>Lowers an error to a warning for an account created before the policy date.</summary>
        /// <param name="severity">The severity the rule would use for an account the policy covers.</param>
        /// <param name="accountCreated">The creation date, or null when it is unknown.</param>
        /// <returns>The severity to report.</returns>
        internal static AdGrantSeverity Strict(AdGrantSeverity severity, DateOnly? accountCreated)
        {
            if (!IsOlderThanRequired(accountCreated))
            {
                return severity;
            }

            if (severity == AdGrantSeverity.Error)
            {
                return AdGrantSeverity.Warning;
            }

            return severity;
        }

        /// <summary>The sentence a lowered finding carries, so the reader knows why it is only a warning.</summary>
        /// <param name="accountCreated">The creation date, or null when it is unknown.</param>
        /// <returns>The sentence, or an empty string when the policy covers the account.</returns>
        internal static string SuffixFor(DateOnly? accountCreated)
        {
            if (!IsOlderThanRequired(accountCreated))
            {
                return string.Empty;
            }

            return " (required for this account only if it uses conversion-based Smart Bidding)";
        }

        /// <summary>True when the creation date is known and is before the policy date.</summary>
        /// <param name="accountCreated">The creation date, or null when it is unknown.</param>
        /// <returns>True when the strict rule does not apply.</returns>
        internal static bool IsOlderThanRequired(DateOnly? accountCreated)
        {
            if (!accountCreated.HasValue)
            {
                return false;
            }

            return accountCreated.Value < TrackingRequiredFrom;
        }
    }
}
