// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.DonationReceipts.Rules;
using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>Builds gifts for the receipt tests.</summary>
    internal static class GiftFixtures
    {
        /// <summary>Builds a cash gift with the given amount and benefits.</summary>
        /// <param name="amountMinor">The amount in minor currency units.</param>
        /// <param name="benefits">The goods or services given in return.</param>
        /// <returns>The gift.</returns>
        internal static Gift CashGift(long amountMinor, IReadOnlyList<GiftBenefit> benefits)
        {
            return new Gift(
                "gift-1",
                "donor-1",
                new DateOnly(2026, 12, 1),
                (GiftKind.Cash, amountMinor, "USD"),
                (null, NonCashCategory.None),
                null,
                benefits);
        }
    }
}
