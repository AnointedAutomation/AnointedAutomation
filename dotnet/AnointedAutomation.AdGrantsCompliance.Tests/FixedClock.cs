// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    /// <summary>A clock that always answers the same UTC date, so a test that names a month never depends on today.</summary>
    internal sealed class FixedClock : TimeProvider
    {
        private readonly DateTimeOffset _now;

        /// <summary>Creates the clock at midnight UTC on one date.</summary>
        /// <param name="year">The year.</param>
        /// <param name="month">The month, 1 to 12.</param>
        /// <param name="day">The day of the month.</param>
        internal FixedClock(int year, int month, int day)
        {
            _now = new DateTimeOffset(year, month, day, 0, 0, 0, TimeSpan.Zero);
        }

        /// <summary>The fixed date.</summary>
        /// <returns>The date the clock was created with.</returns>
        public override DateTimeOffset GetUtcNow()
        {
            return _now;
        }
    }
}
