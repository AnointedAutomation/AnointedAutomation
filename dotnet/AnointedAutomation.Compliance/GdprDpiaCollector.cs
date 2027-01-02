// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Reports the data protection impact assessment, which code can neither trigger nor record.
    /// </summary>
    internal sealed class GdprDpiaCollector : GdprHumanEvidenceCollector
    {
        /// <summary>
        /// The personal data kinds that commonly raise the risk a DPIA addresses.
        /// </summary>
        private static readonly string[] HighRiskFields = { "nationalId", "passport", "iban", "biometric", "health" };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        public GdprDpiaCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GDPR-DPIA";

        /// <summary>
        /// Lists what the assessment must decide and record.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void AddChecklist(ControlResult result)
        {
            result.HumanEvidenceChecklist.Add("Decide whether profiling, large-scale special-category data, systematic monitoring or new technology makes the processing high risk.");
            result.HumanEvidenceChecklist.Add("Attach a DPIA for every high-risk processing activity, or record why none is high risk.");
            result.HumanEvidenceChecklist.Add("Confirm each DPIA describes the processing, assesses necessity and risks, and lists the mitigations.");
            result.HumanEvidenceChecklist.Add("Confirm the DPO was consulted and, where a residual high risk remains, the supervisory authority was consulted first.");
        }

        /// <summary>
        /// Lists the special-category or financial fields the code handles.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void AddEvidence(ControlResult result)
        {
            bool found = false;
            foreach (DetectedField field in Scan.DetectedFields)
            {
                foreach (string highRisk in HighRiskFields)
                {
                    if (!string.Equals(field.Name, highRisk, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    found = true;
                    result.Evidence.Add(new EvidenceItem
                    {
                        Kind = "personal-data",
                        Description = "The code handles the high-risk field '" + field.Name + "', which may need a DPIA.",
                        FilePath = field.FilePath,
                        line = field.line
                    });
                }
            }

            if (!found)
            {
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "scan",
                    Description = "No special-category or financial field was detected; a person must still assess the processing.",
                    FilePath = null,
                    line = 0
                });
            }
        }
    }
}
