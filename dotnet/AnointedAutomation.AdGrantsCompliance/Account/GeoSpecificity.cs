// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{

    /// <summary>How specific a location target is.</summary>
    public enum GeoSpecificity
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>Everywhere.</summary>
        Worldwide = 1,

        /// <summary>A whole country.</summary>
        Country = 2,

        /// <summary>A state, province or region.</summary>
        Region = 3,

        /// <summary>A city or a smaller area.</summary>
        City = 4
    }
}
