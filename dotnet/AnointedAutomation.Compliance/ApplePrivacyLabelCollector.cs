// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Reports the App Privacy nutrition label draft generated from the data inventory. Submitting and confirming the
    /// label happens in App Store Connect, so the control always needs human evidence.
    /// </summary>
    internal sealed class ApplePrivacyLabelCollector : AppStoreCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public ApplePrivacyLabelCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "APPLE-PRIVACY-LABEL";

        /// <summary>
        /// Emits the generated draft as evidence and the console steps as a checklist.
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
                Kind = "draft",
                Description = "App Privacy draft: " + Inventory.Apple.Count + " data type(s), tracking "
                    + (Inventory.Tracking ? "declared" : "not declared") + ", "
                    + Inventory.Sdks.Count + " third-party SDK(s).",
                FilePath = null,
                line = 0
            });

            result.HumanEvidenceChecklist.Add("Review the generated App Privacy draft against the app's real data collection and submit it in App Store Connect.");
            result.HumanEvidenceChecklist.Add("Confirm every third-party SDK's data collection appears in the label, including analytics and crash reporting.");
            if (Inventory.Apple.Count == 0)
            {
                result.HumanEvidenceChecklist.Add("Confirm the app really collects no data before submitting an empty label.");
            }
        }
    }
}
