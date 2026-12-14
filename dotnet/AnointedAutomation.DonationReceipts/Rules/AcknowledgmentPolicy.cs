// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DonationReceipts.Rules
{
    /// <summary>
    /// Decides whether one gift needs a written acknowledgment. The answer is per gift, never per donor: the library
    /// does not combine gifts outside an explicit year-end statement.
    /// </summary>
    public static class AcknowledgmentPolicy
    {
        /// <summary>
        /// Returns <see cref="AcknowledgmentLevel.Required"/> for a cash gift of 250.00 dollars or more and for every
        /// non-cash gift, and <see cref="AcknowledgmentLevel.Recommended"/> for a smaller cash gift.
        /// </summary>
        /// <param name="gift">The gift to judge. Not null.</param>
        /// <returns>The level for this gift.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="gift"/> is null.</exception>
        /// <exception cref="ArgumentException">A cash-type gift has no amount, so its level cannot be judged.</exception>
        public static AcknowledgmentLevel For(Gift gift)
        {
            if (gift == null)
            {
                throw new ArgumentNullException(nameof(gift));
            }

            // IRS Publication 1771, "Written acknowledgment": a gift of 250.00 or more needs a contemporaneous written
            // acknowledgment, and a gift of exactly 250.00 counts.
            // IRS Publication 526, "Records to keep": a non-cash gift of 250.00 or more needs one too. The charity
            // does not know what the donor will value the property at, so it never assumes the gift is under the
            // threshold: every non-cash gift is Required.
            if (gift.Kind == GiftKind.NonCash)
            {
                return AcknowledgmentLevel.Required;
            }

            long? amountMinor = gift.AmountMinor;
            if (!amountMinor.HasValue)
            {
                throw new ArgumentException("Gift " + gift.Id + " has no amount, so its acknowledgment level cannot be judged.");
            }
            if (amountMinor.Value >= IrsRules.AcknowledgmentThresholdMinor)
            {
                return AcknowledgmentLevel.Required;
            }
            return AcknowledgmentLevel.Recommended;
        }
    }
}
