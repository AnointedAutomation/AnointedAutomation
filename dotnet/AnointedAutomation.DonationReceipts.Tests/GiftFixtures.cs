// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.DonationReceipts.Rules;
using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    internal static class GiftFixtures
    {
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
