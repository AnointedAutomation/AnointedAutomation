// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Crawl;

namespace AnointedAutomation.A11yAudit.Cli
{

    /// <summary>What the gate counts: the failures a run adds, every failure, or nothing.</summary>
    internal enum FailOn
    {
        /// <summary>Not determined; the enum convention for value 0. A call never runs the gate in this mode.</summary>
        Unknown = 0,

        /// <summary>Count the failed findings the baseline does not accept. The default.</summary>
        New = 1,

        /// <summary>Count every failed finding, accepted by the baseline or not.</summary>
        Any = 2,

        /// <summary>Count nothing, so the gate always passes; the report still lists every problem.</summary>
        Never = 3
    }
}
