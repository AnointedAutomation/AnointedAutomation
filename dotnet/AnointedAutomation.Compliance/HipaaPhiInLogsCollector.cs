// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Fails when a log, print or trace call passes a PHI field, because the log then holds protected health information.
    /// </summary>
    internal sealed class HipaaPhiInLogsCollector : SharedCollector
    {

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public HipaaPhiInLogsCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports every log call that carries a PHI value, and passes when no log call does.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length && result.Findings.Count < MaxFindings; i++)
                {
                    if (HipaaPracticeMarkers.IsComment(lines[i]))
                    {
                        continue;
                    }

                    if (!HipaaPracticeMarkers.PhiValueInLog.CheckedIsMatch(lines[i]))
                    {
                        continue;
                    }

                    result.status = ControlStatus.Fail;
                    result.Findings.Add(InFile(
                        file.Path,
                        i + 1,
                        FindingSeverity.Critical,
                        "A log or trace call passes a PHI field, so the log itself becomes protected health information."));
                }
            }

            if (result.Findings.Count == 0)
            {
                Pass(result, "No log, print or trace call carries a PHI field.");
            }
        }
    }
}
