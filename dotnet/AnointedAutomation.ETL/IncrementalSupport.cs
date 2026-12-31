// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{
    /// <summary>Checks incremental support against advertised capabilities.</summary>
    public static class IncrementalSupport
    {
        /// <summary>Builds a support report from capabilities.</summary>
        /// <param name="capabilities">Capabilities to check; null means no incremental contract.</param>
        /// <returns>The support report.</returns>
        public static IncrementalSupportReport Check(IncrementalSourceCapabilities? capabilities)
        {
            if (capabilities == null)
            {
                return new IncrementalSupportReport(false, new[] { "The source does not implement the incremental cursor contract." });
            }

            List<string> reasons = new List<string>();
            if (capabilities.CursorKind == IncrementalCursorKind.Unknown)
            {
                reasons.Add("The source does not declare a cursor policy.");
            }

            if (!capabilities.ImmutableKey)
            {
                reasons.Add("The source key is not immutable, so stable identity and version dedupe are unavailable.");
            }

            if (!capabilities.ConsistentUpperBound)
            {
                reasons.Add("The source cannot provide a consistent upper bound, so a complete window cannot be proven.");
            }

            return new IncrementalSupportReport(reasons.Count == 0, reasons);
        }
    }

}
