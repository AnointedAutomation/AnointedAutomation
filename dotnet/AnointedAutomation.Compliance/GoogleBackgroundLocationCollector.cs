// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.ManifestTypes;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Checks that background location is declared with the foreground service type and permission it needs.
    /// </summary>
    internal sealed class GoogleBackgroundLocationCollector : AppStoreCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public GoogleBackgroundLocationCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GOOGLE-BACKGROUND-LOCATION";

        /// <summary>
        /// Requires the background permission, the location foreground service permission and a location service type.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAndroidProject)
            {
                NotApplicable(result, "No Android app was detected: the checkout holds no AndroidManifest.xml.");
                return;
            }

            List<string> permissions = AllPermissions();
            if (!permissions.Contains("ACCESS_BACKGROUND_LOCATION"))
            {
                NotApplicable(result, "The manifest does not request background location.");
                return;
            }

            bool hasServicePermission = permissions.Contains("FOREGROUND_SERVICE_LOCATION");
            bool hasLocationService = false;
            string? serviceName = null;
            foreach (AndroidManifestDocument manifest in Scan.AndroidManifests)
            {
                AndroidService? service = manifest.Services.FirstOrDefault(service => HasType(service.ForegroundServiceType, "location"));
                if (service != null)
                {
                    hasLocationService = true;
                    serviceName = service.Name;
                }
            }

            if (!hasServicePermission)
            {
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "Background location is requested without the FOREGROUND_SERVICE_LOCATION permission.",
                    "ACCESS_BACKGROUND_LOCATION"));
            }

            if (!hasLocationService)
            {
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "Background location is requested but no service declares android:foregroundServiceType=\"location\".",
                    "ACCESS_BACKGROUND_LOCATION"));
            }

            if (result.Findings.Count > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            string backgroundLocationDescription = serviceName == null
                ? "Background location is served by a location service with the required declaration."
                : "Background location is served by " + serviceName + " with the required declaration.";

            result.status = ControlStatus.NeedsHumanEvidence;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "manifest",
                Description = backgroundLocationDescription,
                FilePath = Scan.AndroidManifests[0].Path,
                line = 0
            });
            result.HumanEvidenceChecklist.Add("Complete the Play Console background location declaration and record the required video showing the feature.");
        }
    }
}
