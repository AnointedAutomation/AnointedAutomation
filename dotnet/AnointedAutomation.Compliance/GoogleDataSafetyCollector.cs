// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.ManifestTypes;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// Reports the Play Data safety form draft generated from the data inventory. Submitting the form happens in Play
    /// Console, so the control always needs human evidence.
    /// </summary>
    internal sealed class GoogleDataSafetyCollector : AppStoreCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public GoogleDataSafetyCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GOOGLE-DATA-SAFETY";

        /// <summary>
        /// Emits the generated draft as evidence and the console steps as a checklist.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAndroidProject)
            {
                NotApplicable(result, "No Android app was detected: the checkout holds no AndroidManifest.xml.");
                return;
            }

            result.status = ControlStatus.NeedsHumanEvidence;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "draft",
                Description = "Data safety draft: " + Inventory.Google.Count + " collected data type(s), "
                    + Inventory.GoogleShared.Count + " shared data type(s), "
                    + Inventory.Sdks.Count + " third-party SDK(s).",
                FilePath = null,
                line = 0
            });

            result.HumanEvidenceChecklist.Add("Review the generated Data safety draft and submit it in Play Console > App content.");
            result.HumanEvidenceChecklist.Add("Answer the security practices questions (encryption in transit, deletion request path) for the submitted form.");
            if (Inventory.Sdks.Count > 0)
            {
                result.HumanEvidenceChecklist.Add("Confirm every SDK's data collection is included, because Play holds the app owner responsible for SDK behaviour.");
            }
        }
    }
}
