// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Compliance;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Compliance.Cli
{
    /// <summary>
    /// When the command exits non-zero.
    /// </summary>
    internal enum FailOn
    {
        /// <summary>
        /// Never fail; write the report only.
        /// </summary>
        None = 0,

        /// <summary>
        /// Fail when any control fails.
        /// </summary>
        Any = 1,

        /// <summary>
        /// Fail when a control fails that did not fail in the baseline.
        /// </summary>
        New = 2
    }
}
