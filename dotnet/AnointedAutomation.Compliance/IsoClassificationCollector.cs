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
    /// Passes when the data inventory classifies its fields, fails when it declares fields without a classification,
    /// and does not apply when the checkout declares no inventory.
    /// </summary>
    internal sealed class IsoClassificationCollector : SharedCollector
    {
        /// <summary>
        /// The markers that show a classification is declared.
        /// </summary>
        private static readonly string[] ClassificationTokens = { "classification:", "sensitivity:", "data-class:", "data_class:" };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public IsoClassificationCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on a classified inventory, fails on an unclassified one, and is not applicable without an inventory.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? inventory = FirstInventory();
            if (inventory == null)
            {
                NotApplicable(result, "The checkout declares no data inventory, so there is no classified data to check; the data inventory control covers the missing inventory.");
                return;
            }

            string? token = FirstTokenIn(inventory, ClassificationTokens);
            if (token != null)
            {
                Pass(result, "The data inventory classifies its information ('" + token + "').", inventory.Path, Math.Max(1, inventory.LineOf(token)));
                return;
            }

            int line = Scan.Inventory.Count > 0 ? Scan.Inventory[0].line : 1;
            Fail(result, InFile(
                inventory.Path,
                Math.Max(1, line),
                FindingSeverity.High,
                "The data inventory declares its fields but no classification, so nobody can tell which fields are confidential."));
        }

        /// <summary>
        /// Finds the first data inventory file.
        /// </summary>
        /// <returns>The file, or null.</returns>
        private ScannedFile? FirstInventory()
        {
            return Scan.Files.FirstOrDefault(file => DataInventoryParser.IsInventoryFile(file.Path));
        }
    }
}
