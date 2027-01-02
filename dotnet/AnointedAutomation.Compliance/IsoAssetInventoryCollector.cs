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
    /// Passes when the checkout inventories its information assets through a data or asset inventory, or through a
    /// dependency manifest, and fails when the code handles data but lists nothing.
    /// </summary>
    internal sealed class IsoAssetInventoryCollector : SharedCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public IsoAssetInventoryCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on an inventory or manifest, fails on data handling with neither, and is not applicable otherwise.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? inventory = FindInventory();
            if (inventory != null)
            {
                Pass(
                    result,
                    "An inventory lists the checkout's information assets.",
                    inventory.Path,
                    Math.Max(1, inventory.LineOfAny("field", "asset", "inventory")));
                return;
            }

            ScannedFile? manifest = FindManifest();
            if (manifest != null)
            {
                Pass(result, "A dependency manifest inventories the components the checkout relies on.", manifest.Path, 1);
                return;
            }

            ScannedFile? data = FirstDataFile();
            if (data != null)
            {
                Fail(result, InFile(
                    data.Path,
                    Math.Max(1, data.LineOfAny(IsoPracticeMarkers.DataTokens)),
                    FindingSeverity.High,
                    "The code handles data but the checkout holds no data or asset inventory and no dependency manifest, so nothing lists what the service relies on."));
                return;
            }

            NotApplicable(result, "The checkout handles no inventoriable data and holds no dependency manifest, so there is no asset inventory to check.");
        }

        /// <summary>
        /// Finds a data, personal data or asset inventory.
        /// </summary>
        /// <returns>The inventory file, or null.</returns>
        private ScannedFile? FindInventory()
        {
            foreach (ScannedFile file in Scan.Files)
            {
                string name = Path.GetFileName(file.Path);
                if (DataInventoryParser.IsInventoryFile(file.Path)
                    || name.IndexOf("asset-inventory", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("asset_inventory", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return file;
                }
            }

            return null;
        }

        /// <summary>
        /// Finds a dependency manifest.
        /// </summary>
        /// <returns>The manifest, or null.</returns>
        private ScannedFile? FindManifest()
        {
            foreach (ScannedFile file in Scan.Files)
            {
                string name = Path.GetFileName(file.Path);
                if (IsoPracticeMarkers.ManifestNames.Any(manifest => string.Equals(name, manifest, StringComparison.OrdinalIgnoreCase)))
                {
                    return file;
                }

                if (file.Path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
                {
                    return file;
                }
            }

            return null;
        }

        /// <summary>
        /// Finds the first source file that handles data.
        /// </summary>
        /// <returns>The file, or null.</returns>
        private ScannedFile? FirstDataFile()
        {
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                if (IsoPracticeMarkers.DataTokens.Any(token => file.Contains(token)))
                {
                    return file;
                }
            }

            return null;
        }
    }
}
