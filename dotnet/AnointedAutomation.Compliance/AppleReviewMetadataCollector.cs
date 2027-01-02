// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Reports the App Store Connect metadata only a person can supply: age rating, screenshots, previews, review notes,
    /// a demo account and the export compliance answers.
    /// </summary>
    internal sealed class AppleReviewMetadataCollector : AppStoreCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public AppleReviewMetadataCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "APPLE-REVIEW-METADATA";

        /// <summary>
        /// Lists the console metadata a person must supply.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAppleProject)
            {
                NotApplicable(result, "No iOS app was detected: the checkout holds no Info.plist.");
                return;
            }

            result.status = ControlStatus.NeedsHumanEvidence;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "console",
                Description = "App Store Connect metadata is not stored in the repository and cannot be checked from code.",
                FilePath = null,
                line = 0
            });
            result.HumanEvidenceChecklist.Add("Complete the App Store age rating questionnaire and confirm the result suits the app's content.");
            result.HumanEvidenceChecklist.Add("Supply screenshots and previews for every required device size.");
            result.HumanEvidenceChecklist.Add("Write App Review notes and provide a demo account when the app requires sign-in.");
            result.HumanEvidenceChecklist.Add("Answer the export compliance questions for the encryption the app uses.");
        }
    }
}
