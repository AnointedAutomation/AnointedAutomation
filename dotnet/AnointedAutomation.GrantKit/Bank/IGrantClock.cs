// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit.Bank
{
    /// <summary>
    /// The only source of time for the kit. Every version date comes from here, so the same inputs and the same clock
    /// produce byte-identical output and no code reads the machine clock.
    /// </summary>
    public interface IGrantClock
    {
        /// <summary>The current instant in UTC, as the caller defines it.</summary>
        DateTimeOffset utcNow { get; }
    }
}
