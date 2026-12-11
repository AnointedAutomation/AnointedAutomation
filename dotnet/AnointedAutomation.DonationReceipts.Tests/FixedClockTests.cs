// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.DonationReceipts.Abstractions;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>Covers #826: any issued-on date can be reproduced by injecting a clock.</summary>
    public class FixedClockTests
    {
        /// <summary>Proves the fixed clock answers exactly the date it was created with, not the machine clock.</summary>
        [Fact]
        public void Today_ReturnsGivenDate()
        {
            DateOnly date = new DateOnly(2026, 12, 31);
            FixedClock clock = new FixedClock(date);

            Assert.Equal(date, clock.Today());
        }
    }
}
