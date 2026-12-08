// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The base of the GDPR controls that code cannot prove: each one reports
    /// <see cref="ControlStatus.NeedsHumanEvidence"/> with a checklist of the document or attestation a person must
    /// supply, and gathers whatever the checkout shows to make that checklist concrete.
    /// </summary>
    internal abstract class GdprHumanEvidenceCollector : GdprCollector
    {
        /// <summary>
        /// Creates a collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        protected GdprHumanEvidenceCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// Reports the control as needing human evidence and fills the checklist.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            NeedsHuman(result);
            AddEvidence(result);
            AddChecklist(result);
        }

        /// <summary>
        /// Adds the evidence the checkout already shows.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected abstract void AddEvidence(ControlResult result);

        /// <summary>
        /// Adds the documents or attestations a person must supply.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected abstract void AddChecklist(ControlResult result);
    }

    /// <summary>
    /// Reports the Article 30 record of processing activities, which lives outside the code.
    /// </summary>
    internal sealed class GdprRopaCollector : GdprHumanEvidenceCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        public GdprRopaCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GDPR-ROPA";

        /// <summary>
        /// Records whether a data inventory exists for a person to reconcile with the record.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void AddEvidence(ControlResult result)
        {
            if (Scan.Inventory.Count == 0)
            {
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "scan",
                    Description = "No data inventory was found, so the Article 30 record must be supplied from outside the repository.",
                    FilePath = null,
                    line = 0
                });
                return;
            }

            result.Evidence.Add(new EvidenceItem
            {
                Kind = "inventory",
                Description = "A data inventory declares " + Scan.Inventory.Count
                    + " field(s); a person must reconcile it with the Article 30 record.",
                FilePath = Scan.Inventory[0].FilePath,
                line = Scan.Inventory[0].line
            });
        }

        /// <summary>
        /// Lists what the Article 30 record must contain.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void AddChecklist(ControlResult result)
        {
            result.HumanEvidenceChecklist.Add("Attach the Article 30 record of processing activities, or the documented exemption that applies.");
            result.HumanEvidenceChecklist.Add("Confirm it names the controller and processor roles, the purposes and the categories of data subjects and personal data.");
            result.HumanEvidenceChecklist.Add("Confirm it names the recipients, every third-country transfer and its mechanism, and the retention periods.");
            result.HumanEvidenceChecklist.Add("Confirm it names the security measures and carries a version or review date.");
            result.HumanEvidenceChecklist.Add("Confirm the record matches the data inventory in the repository.");
        }
    }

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
    }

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
    }

    /// <summary>
    /// Reports the data protection officer appointment, which is an organisational decision outside the code.
    /// </summary>
    internal sealed class GdprDpoCollector : GdprHumanEvidenceCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        public GdprDpoCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GDPR-DPO";

        /// <summary>
        /// Records whether any code or document names a DPO contact.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void AddEvidence(ControlResult result)
        {
            ScannedFile? mention = Scan.FirstFileContaining("data protection officer");
            if (mention == null)
            {
                mention = Scan.FirstFileContaining("dpo@");
            }

            result.Evidence.Add(new EvidenceItem
            {
                Kind = mention == null ? "scan" : "document",
                Description = mention == null
                    ? "No DPO mention was found; the appointment is an organisational record."
                    : "A DPO or DPO contact is mentioned; a person must confirm the appointment record.",
                FilePath = mention == null ? null : mention.Path,
                line = mention == null ? 0 : mention.LineOfAny("data protection officer", "dpo@")
            });
        }

        /// <summary>
        /// Lists what the appointment record must contain.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void AddChecklist(ControlResult result)
        {
            result.HumanEvidenceChecklist.Add("Record the decision whether a DPO is required (Article 37) and why.");
            result.HumanEvidenceChecklist.Add("Attach the DPO appointment, its terms and the resources provided (Article 38).");
            result.HumanEvidenceChecklist.Add("Publish the DPO contact details in the privacy notice and give them to the supervisory authority.");
            result.HumanEvidenceChecklist.Add("Confirm the DPO reports to the highest management level and is not told what the outcome of a case should be.");
        }
    }
}
