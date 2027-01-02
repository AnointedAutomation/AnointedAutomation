// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{

    /// <summary>The kind of ad, as the export names it.</summary>
    public enum AdType
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>A text ad.</summary>
        Text = 1,

        /// <summary>A responsive search ad.</summary>
        ResponsiveSearch = 2,

        /// <summary>A responsive display ad.</summary>
        ResponsiveDisplay = 3,

        /// <summary>Any other ad type.</summary>
        Other = 4
    }
}
