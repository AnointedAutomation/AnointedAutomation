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
    /// Checks that every personal data field the code handles is declared in the data inventory with a purpose and a
    /// retention period.
    /// </summary>
    internal sealed class GdprDataInventoryCollector : GdprCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        public GdprDataInventoryCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GDPR-DATA-INVENTORY";

        /// <summary>
        /// Reports every invented field that is missing, every entry without a purpose or retention, and every field the
        /// code handles but the inventory does not name.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (Scan.Inventory.Count == 0)
            {
                if (Scan.DetectedFields.Count == 0)
                {
                    NotApplicable(result, "No personal data field and no data inventory were found in this checkout.");
                    return;
                }

                result.status = ControlStatus.Fail;
                result.Findings.Add(AtFirstPersonalData(
                    FindingSeverity.High,
                    "The code handles personal data (" + DetectedFieldNames()
                        + ") but no data-inventory.yaml declares its fields, purposes and retention periods."));
                return;
            }

            foreach (PersonalDataEntry entry in Scan.Inventory)
            {
                if (string.IsNullOrWhiteSpace(entry.Field))
                {
                    result.Findings.Add(InFile(
                        entry.FilePath,
                        entry.line,
                        FindingSeverity.High,
                        "An inventory entry declares no field."));
                    continue;
                }

                if (string.IsNullOrWhiteSpace(entry.Purpose))
                {
                    result.Findings.Add(InFile(
                        entry.FilePath,
                        entry.line,
                        FindingSeverity.High,
                        "The inventory entry for " + entry.Field + " declares no purpose."));
                }

                if (string.IsNullOrWhiteSpace(entry.Retention))
                {
                    result.Findings.Add(InFile(
                        entry.FilePath,
                        entry.line,
                        FindingSeverity.High,
                        "The inventory entry for " + entry.Field + " declares no retention period."));
                }
            }

            foreach (DetectedField field in Scan.DetectedFields)
            {
                if (Covered(field.Name))
                {
                    continue;
                }

                result.Findings.Add(InFile(
                    field.FilePath,
                    field.line,
                    FindingSeverity.High,
                    "The code handles the personal data field '" + field.Name + "' but the data inventory does not name it."));
            }

            if (result.Findings.Count > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            Pass(
                result,
                "The data inventory declares " + Scan.Inventory.Count
                    + " field(s) with a purpose and a retention period, including every personal data field the code handles.");
        }

        /// <summary>
        /// Tells whether an inventory entry covers a detected field.
        /// </summary>
        /// <param name="name">The canonical field name.</param>
        /// <returns>True when an entry names the field.</returns>
        private bool Covered(string name)
        {
            return Scan.Inventory.Any(entry => entry.Field.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0);
        }
    }
}
