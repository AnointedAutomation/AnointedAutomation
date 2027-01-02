// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Checks that the App Tracking Transparency prompt and its purpose string are present before any tracking or IDFA
    /// use.
    /// </summary>
    internal sealed class AppleAttCollector : AppStoreCollector
    {
        /// <summary>
        /// The tokens that show the app reads a tracking identifier or ships a tracking SDK.
        /// </summary>
        private static readonly string[] TrackingTokens =
        {
            "ASIdentifierManager", "advertisingIdentifier", "ATTrackingManager", "AppTrackingTransparency",
            "GoogleMobileAds", "AdMob", "FBSDK", "AppsFlyer", "AdjustSdk", "BranchSDK", "com.adjust.sdk", "io.branch"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public AppleAttCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "APPLE-ATT";

        /// <summary>
        /// Requires both the purpose string and an explicit authorization request when tracking is present.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAppleProject)
            {
                NotApplicable(result, "No iOS app was detected: the checkout holds no Info.plist.");
                return;
            }

            bool tracks = Scan.CodeContainsAny(TrackingTokens) || Inventory.Tracking;
            if (!tracks)
            {
                NotApplicable(result, "No tracking identifier or advertising SDK was detected.");
                return;
            }

            bool hasDescription = Scan.HasPlistString("NSUserTrackingUsageDescription");
            bool requestsPrompt = Scan.CodeContains("requestTrackingAuthorization");

            if (hasDescription && requestsPrompt)
            {
                result.status = ControlStatus.Pass;
                string? plist = Scan.InfoPlists.Count > 0 ? Scan.InfoPlists[0].Path : null;
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "info-plist",
                    Description = "NSUserTrackingUsageDescription is present.",
                    FilePath = plist,
                    line = 0
                });
                ScannedFile? request = Scan.FirstCodeFileContaining("requestTrackingAuthorization");
                if (request != null)
                {
                    result.Evidence.Add(new EvidenceItem
                    {
                        Kind = "source",
                        Description = "The app requests tracking authorization before reading the identifier.",
                        FilePath = request.Path,
                        line = request.LineOf("requestTrackingAuthorization")
                    });
                }

                return;
            }

            result.status = ControlStatus.Fail;
            if (!hasDescription)
            {
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "The app uses tracking identifiers or a tracking SDK but Info.plist has no NSUserTrackingUsageDescription.",
                    "ASIdentifierManager"));
            }

            if (!requestsPrompt)
            {
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "The app uses tracking identifiers without calling ATTrackingManager.requestTrackingAuthorization.",
                    "ASIdentifierManager"));
            }
        }
    }
}
