// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DonationReceipts.Abstractions
{
    /// <summary>
    /// The only source of "today" for the kit. Every issued-on date comes from here, so a caller controls the date and
    /// no code reads the machine clock.
    /// </summary>
    public interface IClock
    {
        /// <summary>The current calendar date, with no time zone.</summary>
        /// <returns>Today, as the caller defines it.</returns>
        DateOnly Today();
    }
}
