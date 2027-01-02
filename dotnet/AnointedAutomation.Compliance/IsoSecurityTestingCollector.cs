// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.AuditFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Passes when a security scanner runs over the checkout, and fails when no security testing is configured.
    /// </summary>
    internal sealed class IsoSecurityTestingCollector : SharedCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public IsoSecurityTestingCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on a configured security scanner and fails when none exists.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? scanner = FirstFileWith(IsoPracticeMarkers.SecurityScannerTokens, out string? token);
            if (scanner != null && token != null)
            {
                Pass(result, "A security scanner runs over the checkout ('" + token + "').", scanner.Path, Math.Max(1, scanner.LineOf(token)));
                return;
            }

            Fail(result, AtFirstSource(
                FindingSeverity.High,
                "No security testing (CodeQL, Semgrep, Snyk, Dependabot or an equivalent scanner) was found, so a known weakness would reach a release untested."));
        }
    }
}
