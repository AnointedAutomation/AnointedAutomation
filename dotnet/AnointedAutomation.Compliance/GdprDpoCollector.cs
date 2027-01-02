// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{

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
    }
}
