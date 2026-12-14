// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DonationReceipts.Rules
{
    /// <summary>
    /// The dollar thresholds the IRS sets for charitable acknowledgments and disclosures. They are legal facts rather
    /// than tunables, so they live here as named constants instead of options, and no rule guesses at them.
    /// </summary>
    public static class IrsRules
    {
        /// <summary>
        /// The amount at or above which a donor needs a contemporaneous written acknowledgment from the charity:
        /// 250.00 US dollars in integer minor units. IRS Publication 1771, "Written acknowledgment".
        /// </summary>
        public const long AcknowledgmentThresholdMinor = 25000;

        /// <summary>
        /// The payment over which a quid pro quo contribution must be disclosed in writing: 75.00 US dollars in
        /// integer minor units. IRS Publication 1771, "Quid pro quo contributions". The test uses the full payment,
        /// not the deductible part.
        /// </summary>
        public const long QuidProQuoThresholdMinor = 7500;
    }
}
