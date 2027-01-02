// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{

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
    }
}
