// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Scheduling;
using System;
using Xunit;

namespace AnointedAutomation.Scheduling.Tests
{
    /// <summary>Tests resolving local wall-clock times across daylight saving changes.</summary>
    public class LocalTimeResolverTests
    {

        /// <summary>Proves that a fall-back overlap (01:30 on 2027-11-07 in New York) returns the earlier instant (05:30Z).</summary>
        [Fact]
        public void ToInstant_FallBackOverlap_ReturnsEarlierInstant()
        {
            TimeZoneInfo ny = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
            DateTime local = new DateTime(2027, 11, 7, 1, 30, 0, DateTimeKind.Unspecified);
            DateTimeOffset instant = LocalTimeResolver.ToInstant(local, ny);
            Assert.Equal(new DateTimeOffset(2027, 11, 7, 5, 30, 0, TimeSpan.Zero), instant);
        }
        /// <summary>Proves that a spring-forward gap (02:30 on 2027-03-14 in New York) shifts forward by one hour to 03:30 EDT (07:30Z).</summary>
        [Fact]
        public void ToInstant_SpringForwardGap_ShiftsForwardOneHour()
        {
            TimeZoneInfo ny = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
            DateTime local = new DateTime(2027, 3, 14, 2, 30, 0, DateTimeKind.Unspecified);
            DateTimeOffset instant = LocalTimeResolver.ToInstant(local, ny);
            Assert.Equal(new DateTimeOffset(2027, 3, 14, 7, 30, 0, TimeSpan.Zero), instant);
        }
    }
}