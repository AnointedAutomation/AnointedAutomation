// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace AnointedAutomation.Compliance
{
    internal static class EvidenceFindingLimits
    {
        /// <summary>
        /// The maximum number of findings one control reports, so a large checkout cannot flood the report.
        /// </summary>
        internal const int MaxFindings = 25;
    }
}
