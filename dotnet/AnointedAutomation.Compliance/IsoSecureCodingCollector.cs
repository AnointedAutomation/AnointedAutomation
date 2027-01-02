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
    /// Fails on dynamic evaluation, an unsafe HTML sink or a query built by concatenation, and passes when the code uses
    /// none of them.
    /// </summary>
    internal sealed class IsoSecureCodingCollector : SharedCollector
    {

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public IsoSecureCodingCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports dangerous coding patterns, and otherwise passes or is not applicable without code.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            int reported = 0;
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length && reported < MaxFindings; i++)
                {
                    if (IsoPracticeMarkers.IsCommentLine(lines[i]) || !MatchesDangerousPattern(lines[i]))
                    {
                        continue;
                    }

                    result.status = ControlStatus.Fail;
                    result.Findings.Add(InFile(
                        file.Path,
                        i + 1,
                        FindingSeverity.High,
                        "A dangerous coding pattern is used (dynamic evaluation, an unsafe HTML sink or a query built by concatenation), which secure coding prohibits."));
                    reported++;
                }
            }

            if (result.Findings.Count > 0)
            {
                return;
            }

            ScannedFile? source = FirstSourceFile();
            if (source == null)
            {
                NotApplicable(result, "The checkout holds no source file, so there is no coding practice to check.");
                return;
            }

            Pass(result, "No dynamic evaluation, unsafe HTML sink or string-built query was found.", source.Path, 1);
        }

        /// <summary>
        /// Tells whether a line matches one of the prohibited patterns.
        /// </summary>
        /// <param name="line">The line to read.</param>
        /// <returns>True when the line uses one of them.</returns>
        private static bool MatchesDangerousPattern(string line)
        {
            return IsoPracticeMarkers.DangerousPatterns.Any(pattern => pattern.CheckedIsMatch(line));
        }
    }
}
