// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;
using static AnointedAutomation.Utility.Text.TextSegments;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Checks that every third-party processor endpoint is covered by a documented transfer mechanism.
    /// </summary>
    internal sealed class GdprTransferCollector : GdprCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        public GdprTransferCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GDPR-TRANSFERS";

        /// <summary>
        /// Reports processor calls with no transfer document, and processors the document does not name.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            List<GdprTransferPoint> points = GdprTransferScan.Points(Scan);
            if (points.Count == 0)
            {
                NotApplicable(result, "No third-party processor endpoint was found in this checkout.");
                return;
            }

            ScannedFile? record = GdprTransferScan.Record(Scan);
            if (record == null)
            {
                result.status = ControlStatus.Fail;
                GdprTransferPoint first = points[0];
                result.Findings.Add(InFile(
                    first.FilePath,
                    first.line,
                    FindingSeverity.High,
                    "The code calls " + points.Count + " third-party processor endpoint(s) (" + HostList(points)
                        + ") but no transfer document records an adequacy decision or the standard contractual clauses."));
                return;
            }

            foreach (GdprTransferPoint point in points)
            {
                if (record.Text.IndexOf(point.Host, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }

                result.Findings.Add(InFile(
                    point.FilePath,
                    point.line,
                    FindingSeverity.Medium,
                    "The transfer record does not name the processor " + point.Host + "."));
            }

            if (result.Findings.Count > 0)
            {
                result.status = ControlStatus.Partial;
                return;
            }

            Pass(
                result,
                "The transfer record names all " + points.Count + " processor endpoint(s): " + HostList(points) + ".",
                record.Path,
                GdprTransferScan.RecordLine(record));
        }

        /// <summary>
        /// Renders the detected hosts.
        /// </summary>
        /// <param name="points">The transfer points.</param>
        /// <returns>The hosts, separated by commas.</returns>
        private static string HostList(List<GdprTransferPoint> points)
        {
            List<string> hosts = new List<string>();
            foreach (GdprTransferPoint point in points)
            {
                hosts.Add(point.Host);
            }

            return string.Join(", ", hosts);
        }
    }
}
