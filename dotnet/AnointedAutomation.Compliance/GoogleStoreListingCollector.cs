// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.ManifestTypes;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Reports the Play Console listing metadata only a person can supply: the content rating questionnaire, store
    /// listing, screenshots, app access instructions and ads declaration.
    /// </summary>
    internal sealed class GoogleStoreListingCollector : AppStoreCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public GoogleStoreListingCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GOOGLE-STORE-LISTING";

        /// <summary>
        /// Lists the console metadata a person must supply.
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
                Kind = "console",
                Description = "Play Console listing metadata is not stored in the repository and cannot be checked from code.",
                FilePath = null,
                line = 0
            });
            result.HumanEvidenceChecklist.Add("Complete the Play Console content rating questionnaire.");
            result.HumanEvidenceChecklist.Add("Supply the store listing, screenshots and feature graphic for every required form factor.");
            result.HumanEvidenceChecklist.Add("Provide app access instructions and a demo account when the app requires sign-in.");
            result.HumanEvidenceChecklist.Add("Complete the ads declaration and confirm it matches what the app shows.");
        }
    }
}
