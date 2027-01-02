// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{

    /// <summary>The conversion action category the account records.</summary>
    public enum ConversionCategory
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>The <c>Other</c> category the policy asks for.</summary>
        Other = 1,

        /// <summary>Any other category, which does not qualify.</summary>
        None = 2
    }
}
