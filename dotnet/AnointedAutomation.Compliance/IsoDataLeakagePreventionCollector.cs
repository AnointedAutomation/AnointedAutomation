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
    /// Fails when a log or print call passes a credential, a secret or a personal identifier, and passes when nothing
    /// leaks into the log.
    /// </summary>
    internal sealed class IsoDataLeakagePreventionCollector : SharedCollector
    {

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public IsoDataLeakagePreventionCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports a log call that carries a secret, and otherwise passes or is not applicable without code.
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
                    if (IsCodeComment(lines[i]))
                    {
                        continue;
                    }

                    if (!IsoPracticeMarkers.LeaksSecret(lines[i]))
                    {
                        continue;
                    }

                    result.status = ControlStatus.Fail;
                    result.Findings.Add(InFile(
                        file.Path,
                        i + 1,
                        FindingSeverity.High,
                        "A log or print call passes a credential, a secret or a personal identifier, so the value leaves the process in the log."));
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
                NotApplicable(result, "The checkout holds no source file, so there is no log call that could leak data.");
                return;
            }

            Pass(result, "No log or print call passes a credential, a secret or a personal identifier.", source.Path, 1);
        }
    }
}
