// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Inventories the third-party SDKs and their data collection, so the App Privacy label and Data safety form can
    /// disclose them. The disclosure itself happens in the store console.
    /// </summary>
    internal sealed class SharedSdkInventoryCollector : AppStoreCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        /// <param name="profile">The store the control belongs to.</param>
        public SharedSdkInventoryCollector(MobileProjectScan scan, StoreDataInventory inventory, AppStoreProfile profile)
            : base(scan, inventory, profile)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "APPSTORE-SDK-INVENTORY";

        /// <summary>
        /// Reports each SDK and its data collection, and asks a person to disclose them.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            bool present = Profile == AppStoreProfile.Apple ? Scan.HasAppleProject : Scan.HasAndroidProject;
            if (!present)
            {
                NotApplicable(result, "No app project for this store was detected.");
                return;
            }

            if (Inventory.Sdks.Count == 0)
            {
                result.status = ControlStatus.Pass;
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "scan",
                    Description = "No known third-party SDK was found in the dependency manifests or source.",
                    FilePath = null,
                    line = 0
                });
                return;
            }

            result.status = ControlStatus.NeedsHumanEvidence;
            foreach (DetectedSdk sdk in Inventory.Sdks)
            {
                string role = DescribeRole(sdk);
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "sdk",
                    Description = sdk.Name + " (" + role + ") collects " + sdk.Signals.Count + " detected data type(s).",
                    FilePath = null,
                    line = 0
                });

                if (sdk.Analytics || sdk.CrashReporting)
                {
                    result.HumanEvidenceChecklist.Add("Disclose " + sdk.Name + " and its " + role + " data in the privacy label and Data safety form.");
                }
            }

            result.HumanEvidenceChecklist.Add("Confirm the SDK inventory against the resolved dependency lock files, not only direct dependencies.");
        }

        private static string DescribeRole(DetectedSdk sdk)
        {
            List<string> roles = new List<string>();
            if (sdk.Analytics)
            {
                roles.Add("analytics");
            }

            if (sdk.CrashReporting)
            {
                roles.Add("crash reporting");
            }

            if (sdk.Advertising)
            {
                roles.Add("advertising");
            }

            return roles.Count == 0 ? "other" : string.Join(" and ", roles);
        }
    }
}
