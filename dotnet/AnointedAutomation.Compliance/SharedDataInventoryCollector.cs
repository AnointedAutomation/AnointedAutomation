// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Fails when the code handles personal or confidential data but no inventory names its fields, purposes and
    /// retention periods; passes on a complete inventory; and does not apply when the code handles no such data.
    /// </summary>
    internal sealed class SharedDataInventoryCollector : SharedCollector
    {
        /// <summary>
        /// The markers that show the code handles data that must be inventoried.
        /// </summary>
        private static readonly string[] DataTokens =
        {
            "email", "phone", "postaladdress", "dateofbirth", "socialsecurity", "ssn", "patient", "diagnosis",
            "medicalrecord", "healthdata", "insurance", "creditcard", "accountnumber", "fullname"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public SharedDataInventoryCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Validates the inventory entries, or fails when data is handled with no inventory at all.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (Scan.Inventory.Count == 0)
            {
                ScannedFile? data = FirstDataFile();
                if (data == null)
                {
                    NotApplicable(result, "The checkout handles no personal or confidential data and declares no data inventory.");
                    return;
                }

                Fail(result, InFile(
                    data.Path,
                    data.LineOfAny(DataTokens),
                    FindingSeverity.High,
                    "The code handles personal or confidential data but no data-inventory.yaml declares its fields, purposes and retention periods."));
                return;
            }

            foreach (PersonalDataEntry entry in Scan.Inventory)
            {
                if (string.IsNullOrWhiteSpace(entry.Field))
                {
                    result.Findings.Add(InFile(entry.FilePath, entry.line, FindingSeverity.High, "An inventory entry declares no field."));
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

            if (result.Findings.Count > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            Pass(
                result,
                "The data inventory declares " + Scan.Inventory.Count + " field(s) with a purpose and a retention period.",
                Scan.Inventory[0].FilePath,
                Scan.Inventory[0].line);
        }

        /// <summary>
        /// Finds the first product source file that handles data requiring an inventory.
        /// </summary>
        /// <returns>The file, or null when none does.</returns>
        private ScannedFile? FirstDataFile()
        {
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                if (DataTokens.Any(token => file.Contains(token)))
                {
                    return file;
                }
            }

            return null;
        }
    }
}
