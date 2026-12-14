// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DonationReceipts.Abstractions
{
    /// <summary>
    /// A clock that always answers the same date. Useful in tests and for reproducing an acknowledgment exactly.
    /// </summary>
    public sealed class FixedClock : IClock
    {
        private readonly DateOnly _today;

        /// <summary>Creates a clock fixed to one date.</summary>
        /// <param name="today">The date the clock always answers.</param>
        public FixedClock(DateOnly today)
        {
            _today = today;
        }

        /// <summary>The date the clock was created with.</summary>
        /// <returns>The fixed date.</returns>
        public DateOnly Today()
        {
            return _today;
        }
    }
}
