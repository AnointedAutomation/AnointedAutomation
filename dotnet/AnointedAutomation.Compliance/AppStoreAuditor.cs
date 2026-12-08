// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// Runs the Apple App Store and Google Play readiness profiles over one checkout. It reads the app's code and
    /// configuration only: passing does not guarantee store approval, and console-only items stay human evidence.
    /// </summary>
    public static class AppStoreAuditor
    {
        /// <summary>
        /// The minimum target API level Google Play requires for new apps and updates when this check was written
        /// (Android 16, API 36). Raise it when Google raises the requirement.
        /// </summary>
        public const int RequiredTargetApiLevel = 36;

        /// <summary>
        /// Audits a checkout for both stores.
        /// </summary>
        /// <param name="context">The checkout to inspect.</param>
        /// <param name="toolVersion">The version of the tool producing the runs.</param>
        /// <returns>
        /// One validated <see cref="ComplianceRun"/> with the <see cref="ComplianceFramework.AppStores"/> framework per
        /// store, plus the Apple privacy label and Google Data safety drafts built from the same scan.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> or <paramref name="toolVersion"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="toolVersion"/> is empty.</exception>
        /// <exception cref="InvalidOperationException">A run is not consistent.</exception>
        public static AppStoreReadiness Audit(CollectorContext context, string toolVersion)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (toolVersion == null)
            {
                throw new ArgumentNullException(nameof(toolVersion));
            }

            if (toolVersion.Trim().Length == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(toolVersion), "An app-store audit needs a tool version.");
            }

            MobileProjectScan scan = MobileProjectScan.Load(context);
            StoreDataInventory inventory = StoreDataInventory.Build(scan);

            ComplianceRun apple = CollectorRunner.Run(
                ComplianceFramework.AppStores,
                toolVersion,
                context,
                AppStoreCollectorFactory.Create(AppStoreProfile.Apple, scan, inventory));
            apple.Id = "appstore-apple";
            apple.Validate();

            ComplianceRun google = CollectorRunner.Run(
                ComplianceFramework.AppStores,
                toolVersion,
                context,
                AppStoreCollectorFactory.Create(AppStoreProfile.Google, scan, inventory));
            google.Id = "appstore-google";
            google.Validate();

            ApplePrivacyLabelDraft label = new ApplePrivacyLabelDraft
            {
                tracking = inventory.Tracking,
                TrackingDomains = inventory.TrackingDomains,
                ThirdPartySdks = SdkNames(inventory)
            };
            foreach (DataCategoryDraft item in inventory.Apple)
            {
                label.DataCollected.Add(item);
            }

            GoogleDataSafetyDraft dataSafety = new GoogleDataSafetyDraft
            {
                ThirdPartySdks = SdkNames(inventory)
            };
            foreach (DataCategoryDraft item in inventory.Google)
            {
                dataSafety.DataCollected.Add(item);
            }

            foreach (DataCategoryDraft item in inventory.GoogleShared)
            {
                dataSafety.DataShared.Add(item);
            }

            AppStoreReadiness readiness = new AppStoreReadiness
            {
                Apple = apple,
                Google = google,
                ApplePrivacyLabel = label,
                GoogleDataSafety = dataSafety
            };
            readiness.Validate();
            return readiness;
        }

        /// <summary>
        /// Lists the names of the detected SDKs.
        /// </summary>
        /// <param name="inventory">The data inventory.</param>
        /// <returns>The SDK names.</returns>
        private static System.Collections.Generic.List<string> SdkNames(StoreDataInventory inventory)
        {
            System.Collections.Generic.List<string> names = new System.Collections.Generic.List<string>();
            foreach (DetectedSdk sdk in inventory.Sdks)
            {
                names.Add(sdk.Name);
            }

            return names;
        }
    }
}
