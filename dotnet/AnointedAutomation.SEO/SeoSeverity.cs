// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO
{
    /// <summary>
    /// How much a <see cref="SeoFinding"/> matters. <see cref="None"/> is the undetermined value (the enum convention
    /// for value 0); it is never produced by a checker.
    /// </summary>
    public enum SeoSeverity
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>Worth knowing, nothing to fix.</summary>
        Info = 1,

        /// <summary>A real problem that does not break machine reading.</summary>
        Warning = 2,

        /// <summary>The page or file cannot be read correctly by the crawler or agent it targets.</summary>
        Error = 3
    }
}
