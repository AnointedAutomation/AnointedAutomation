// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace AnointedAutomation.Compliance
{
    internal static class AuditFindingLimits
    {
        /// <summary>
        /// The maximum number of findings one control reports.
        /// </summary>
        internal const int MaxFindings = 20;
    }
}
