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
    /// Passes when the checkout exposes endpoints, validates input and uses no dangerous coding pattern, fails when a
    /// practice of the secure development life cycle is missing, and does not apply when the checkout holds no code.
    /// </summary>
    internal sealed class IsoSecureDevelopmentCollector : SharedCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public IsoSecureDevelopmentCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports the missing practice of the secure development life cycle, and passes when all of them are present.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? source = FirstSourceFile();
            if (source == null)
            {
                NotApplicable(result, "The checkout holds no source file, so there is no secure development process to check.");
                return;
            }

            ScannedFile? scanner = FirstFileWith(IsoPracticeMarkers.SecurityScannerTokens, out string? scannerToken);
            if (scanner == null || scannerToken == null)
            {
                Fail(result, InFile(
                    source.Path,
                    1,
                    FindingSeverity.High,
                    "The secure development life cycle runs no security testing: no security scanner was found in the checkout."));
                return;
            }

            ScannedFile? endpoint = FirstCodeOrConfigWith(IsoPracticeMarkers.EndpointTokens, out string? endpointToken);
            if (endpoint != null && endpointToken != null)
            {
                ScannedFile? validation = FirstCodeOrConfigWith(IsoPracticeMarkers.ValidationTokens, out _);
                if (validation == null)
                {
                    Fail(result, InFile(
                        endpoint.Path,
                        endpoint.LineOf(endpointToken),
                        FindingSeverity.High,
                        "The secure development life cycle sets no application security requirement: an endpoint is exposed but no input validation was found."));
                    return;
                }
            }

            if (HasDangerousCode(result))
            {
                return;
            }

            Pass(result, "The secure development life cycle runs security testing, states its security requirements and enforces secure coding.", scanner.Path, Math.Max(1, scanner.LineOf(scannerToken)));
        }

        private bool HasDangerousCode(ControlResult result)
        {
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    if (IsoPracticeMarkers.IsCommentLine(lines[i]))
                    {
                        continue;
                    }

                    if (MatchesDangerous(lines[i]))
                    {
                        Fail(result, InFile(
                            file.Path,
                            i + 1,
                            FindingSeverity.High,
                            "The secure development life cycle does not enforce secure coding: a dangerous pattern is used in the source."));
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Tells whether a line matches one of the prohibited coding patterns.
        /// </summary>
        /// <param name="line">The line to read.</param>
        /// <returns>True when the line uses one of them.</returns>
        private static bool MatchesDangerous(string line)
        {
            return IsoPracticeMarkers.DangerousPatterns.Any(pattern => pattern.CheckedIsMatch(line));
        }
    }
}
