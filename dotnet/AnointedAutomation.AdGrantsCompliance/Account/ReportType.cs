// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{
    /// <summary>One CSV report a person downloads from Google Ads.</summary>
    public enum ReportType
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>The campaign report.</summary>
        Campaign = 1,

        /// <summary>The ad group report.</summary>
        AdGroup = 2,

        /// <summary>The ad report.</summary>
        Ad = 3,

        /// <summary>The keyword report, which carries the Quality Score.</summary>
        Keyword = 4,

        /// <summary>The sitelink asset report.</summary>
        SitelinkAsset = 5,

        /// <summary>The conversion action report.</summary>
        Conversion = 6,

        /// <summary>The monthly account performance report, which may hold one row per campaign per month.</summary>
        MonthlyAccountStats = 7,

        /// <summary>The campaign location report.</summary>
        Location = 8
    }
}
