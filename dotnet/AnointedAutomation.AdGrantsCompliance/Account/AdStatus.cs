// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{

    /// <summary>The served state of an ad.</summary>
    public enum AdStatus
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>The ad can serve.</summary>
        Enabled = 1,

        /// <summary>The ad is paused.</summary>
        Paused = 2,

        /// <summary>The ad is removed.</summary>
        Removed = 3
    }
}
