// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{

    /// <summary>The served state of a campaign, an ad group or a keyword, as the export names it.</summary>
    public enum EntityStatus
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>The entity can serve.</summary>
        Enabled = 1,

        /// <summary>The entity is paused.</summary>
        Paused = 2,

        /// <summary>The entity is removed.</summary>
        Removed = 3
    }
}
