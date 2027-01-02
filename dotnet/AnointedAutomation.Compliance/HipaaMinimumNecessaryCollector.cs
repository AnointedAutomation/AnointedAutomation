// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Fails when a query reads every column of a PHI table, and passes when the query names the columns it needs.
    /// </summary>
    internal sealed class HipaaMinimumNecessaryCollector : SharedCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public HipaaMinimumNecessaryCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Fails on a select-all PHI query, passes on a query that names its columns and is not applicable without one.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? phiQuery = null;
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                if (HasOverbroadQuery(file, result, ref phiQuery))
                {
                    return;
                }
            }

            if (phiQuery != null)
            {
                Pass(
                    result,
                    "The queries against PHI tables name the columns they read.",
                    phiQuery.Path,
                    Math.Max(1, phiQuery.LineOfAny("from patient", "from medical", "from health", "from phi", "from clinical")));
                return;
            }

            NotApplicable(result, "The checkout runs no query against a PHI table, so minimum necessary does not apply to its code.");
        }

        private bool HasOverbroadQuery(ScannedFile file, ControlResult result, ref ScannedFile? phiQuery)
        {
            string[] lines = file.Text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                if (HipaaPracticeMarkers.IsComment(lines[i]))
                {
                    continue;
                }

                if (HipaaPracticeMarkers.SelectAllFromPhi.CheckedIsMatch(lines[i]))
                {
                    Fail(result, InFile(
                        file.Path,
                        i + 1,
                        FindingSeverity.Medium,
                        "A query reads every column of a PHI table, which is more than the minimum necessary for the task."));
                    return true;
                }

                if (phiQuery == null && HipaaPracticeMarkers.QueryFromPhi.CheckedIsMatch(lines[i]))
                {
                    phiQuery = file;
                }
            }
            return false;
        }
    }
}
