// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

using static AnointedAutomation.SEO.Llms.WebUrls;

namespace AnointedAutomation.SEO.Robots
{
    /// <summary>A Content Signal value: <see cref="None"/> means the signal is not stated.</summary>
    public enum ContentSignalValue
    {
        /// <summary>Not stated.</summary>
        None = 0,

        /// <summary>Yes (may be used this way).</summary>
        Yes = 1,

        /// <summary>No (may not be used this way).</summary>
        No = 2
    }
}
