// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit
{
    /// <summary>
    /// Supplies the current time to the kit, so that no output depends on the machine clock. Tests use
    /// <see cref="FixedGrantClock"/>.
    /// </summary>
    public interface IGrantClock
    {
        /// <summary>The current instant, always with a zero offset.</summary>
        DateTimeOffset utcNow { get; }
    }
}
