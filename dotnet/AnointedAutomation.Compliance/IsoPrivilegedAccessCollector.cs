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
    /// Passes when an administrative route carries a role or policy guard, fails when it is exposed without one, and
    /// does not apply when the checkout exposes no privileged route.
    /// </summary>
    internal sealed class IsoPrivilegedAccessCollector : SharedCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public IsoPrivilegedAccessCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports a privileged route without a guard, passes on a guarded one, and is not applicable without one.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? privileged = null;
            int line = 0;
            foreach (ScannedFile file in Scan.CodeOrConfigFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    if (Contains(lines[i], IsoPracticeMarkers.EndpointTokens) && Contains(lines[i], IsoPracticeMarkers.PrivilegedRouteTokens))
                    {
                        privileged = file;
                        line = i + 1;
                        break;
                    }
                }

                if (privileged != null)
                {
                    break;
                }
            }

            if (privileged == null)
            {
                NotApplicable(result, "The checkout exposes no privileged route, so privileged access rights do not apply to its code.");
                return;
            }

            ScannedFile? guard = FirstCodeOrConfigWith(IsoPracticeMarkers.GuardTokens, out string? guardToken);
            if (guard != null && guardToken != null)
            {
                Pass(result, "A privileged route is guarded by a role or policy check ('" + guardToken + "').", guard.Path, guard.LineOf(guardToken));
                return;
            }

            Fail(result, InFile(
                privileged.Path,
                line,
                FindingSeverity.High,
                "An administrative route is exposed but no role or policy check was found, so any caller that reaches it has privileged access."));
        }

        /// <summary>
        /// Tells whether a line carries one of the tokens, ignoring case.
        /// </summary>
        /// <param name="line">The line to read.</param>
        /// <param name="tokens">The tokens to look for.</param>
        /// <returns>True when one token occurs.</returns>
        private static bool Contains(string line, string[] tokens)
        {
            return tokens.Any(token => line.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0);
        }
    }
}
