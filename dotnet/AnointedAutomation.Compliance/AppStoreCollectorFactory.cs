// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// Assembles the controls of one store profile in catalog order.
    /// </summary>
    internal static class AppStoreCollectorFactory
    {
        /// <summary>
        /// Creates the collectors for a store.
        /// </summary>
        /// <param name="profile">The store to check.</param>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        /// <returns>The collectors, in the order the controls appear in the catalog.</returns>
        /// <exception cref="ArgumentException"><paramref name="profile"/> is not a store.</exception>
        public static IReadOnlyList<IComplianceCollector> Create(
            AppStoreProfile profile,
            MobileProjectScan scan,
            StoreDataInventory inventory)
        {
            List<IComplianceCollector> collectors = new List<IComplianceCollector>();
            if (profile == AppStoreProfile.Apple)
            {
                collectors.Add(new ApplePrivacyManifestCollector(scan, inventory));
                collectors.Add(new ApplePrivacyLabelCollector(scan, inventory));
                collectors.Add(new AppleAttCollector(scan, inventory));
                collectors.Add(new AppleAccountDeletionCollector(scan, inventory));
                collectors.Add(new AppleSignInCollector(scan, inventory));
                collectors.Add(new AppleInAppPurchaseCollector(scan, inventory));
                collectors.Add(new AppleInfoPlistUsageCollector(scan, inventory));
                collectors.Add(new ApplePrivateApiCollector(scan, inventory));
                collectors.Add(new AppleAtsCollector(scan, inventory));
                collectors.Add(new AppleReviewMetadataCollector(scan, inventory));
                collectors.Add(new SharedPrivacyPolicyCollector(scan, inventory, profile));
                collectors.Add(new SharedSecretsCollector(scan, inventory, profile));
                collectors.Add(new SharedSdkInventoryCollector(scan, inventory, profile));
                return collectors;
            }

            if (profile == AppStoreProfile.Google)
            {
                collectors.Add(new GoogleDataSafetyCollector(scan, inventory));
                collectors.Add(new GoogleTargetApiCollector(scan, inventory));
                collectors.Add(new GooglePermissionsCollector(scan, inventory));
                collectors.Add(new GoogleBackgroundLocationCollector(scan, inventory));
                collectors.Add(new GoogleForegroundServiceCollector(scan, inventory));
                collectors.Add(new GoogleAccountDeletionCollector(scan, inventory));
                collectors.Add(new GooglePlayBillingCollector(scan, inventory));
                collectors.Add(new GoogleFamiliesCollector(scan, inventory));
                collectors.Add(new GoogleStoreListingCollector(scan, inventory));
                collectors.Add(new SharedPrivacyPolicyCollector(scan, inventory, profile));
                collectors.Add(new SharedSecretsCollector(scan, inventory, profile));
                collectors.Add(new SharedSdkInventoryCollector(scan, inventory, profile));
                return collectors;
            }

            throw new ArgumentException("The app-store profile must be Apple or Google.", nameof(profile));
        }
    }
}
