// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Reports the data processing agreements with the processors the code calls.
    /// </summary>
    internal sealed class GdprProcessorDpaCollector : GdprHumanEvidenceCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        public GdprProcessorDpaCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GDPR-PROCESSOR-DPA";

        /// <summary>
        /// Lists the agreements a person must attach.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void AddChecklist(ControlResult result)
        {
            List<GdprTransferPoint> points = GdprTransferScan.Points(Scan);
            foreach (GdprTransferPoint point in points)
            {
                result.HumanEvidenceChecklist.Add("Attach the signed data processing agreement with " + point.Host + ".");
            }

            result.HumanEvidenceChecklist.Add("Confirm every processor in the data inventory has a signed agreement that covers its instructions and sub-processors.");
            result.HumanEvidenceChecklist.Add("Confirm the agreements record the security measures, breach notification and deletion on termination.");
        }

        /// <summary>
        /// Lists the processor endpoints the code calls.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void AddEvidence(ControlResult result)
        {
            List<GdprTransferPoint> points = GdprTransferScan.Points(Scan);
            if (points.Count == 0)
            {
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "scan",
                    Description = "No known third-party processor endpoint was found; confirm no other processor receives personal data.",
                    FilePath = null,
                    line = 0
                });
                return;
            }

            foreach (GdprTransferPoint point in points)
            {
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "processor",
                    Description = "The code calls the processor " + point.Host + ".",
                    FilePath = point.FilePath,
                    line = point.line
                });
            }
        }
    }
}
