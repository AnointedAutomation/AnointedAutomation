// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{

    /// <summary>The campaign type, as the export names it.</summary>
    public enum CampaignType
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>A Search campaign.</summary>
        Search = 1,

        /// <summary>A Smart campaign.</summary>
        Smart = 2,

        /// <summary>A Display campaign.</summary>
        Display = 3,

        /// <summary>A Performance Max campaign.</summary>
        PerformanceMax = 4,

        /// <summary>A Video campaign.</summary>
        Video = 5,

        /// <summary>A Shopping campaign.</summary>
        Shopping = 6,

        /// <summary>A Demand Gen campaign.</summary>
        DemandGen = 7,

        /// <summary>An App campaign.</summary>
        App = 8
    }
}
