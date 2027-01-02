// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.ManifestTypes;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Checks that foreground services declare their types and request the matching permissions.
    /// </summary>
    internal sealed class GoogleForegroundServiceCollector : AppStoreCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public GoogleForegroundServiceCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GOOGLE-FOREGROUND-SERVICE";

        /// <summary>
        /// Requires a type on every service and a matching FOREGROUND_SERVICE_* permission.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAndroidProject)
            {
                NotApplicable(result, "No Android app was detected: the checkout holds no AndroidManifest.xml.");
                return;
            }

            List<KeyValuePair<AndroidService, string>> services = new List<KeyValuePair<AndroidService, string>>();
            List<string> permissions = new List<string>();
            CollectServices(services, permissions);

            bool declaresForegroundPermission = permissions.Contains("FOREGROUND_SERVICE");
            if (services.Count == 0 && !declaresForegroundPermission)
            {
                NotApplicable(result, "The manifest declares no foreground service.");
                return;
            }

            CheckServiceDeclarations(result, services, permissions);

            if (declaresForegroundPermission && services.Count == 0 && Scan.CodeContains("startForeground"))
            {
                result.Findings.Add(At(
                    FindingSeverity.Medium,
                    "The code starts a foreground service but the manifest declares no service.",
                    "startForeground"));
            }

            CheckServiceTypes(result, services, permissions);

            if (result.Findings.Count > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            result.status = ControlStatus.Pass;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "manifest",
                Description = "Every declared service carries a foreground service type with its matching permission.",
                FilePath = Scan.AndroidManifests[0].Path,
                line = 0
            });
        }

        private void CheckServiceDeclarations(ControlResult result, List<KeyValuePair<AndroidService, string>> services, List<string> permissions)
        {
            bool declaresForegroundPermission = permissions.Contains("FOREGROUND_SERVICE");
            foreach (KeyValuePair<AndroidService, string> entry in services)
            {
                AndroidService service = entry.Key;
                if (string.IsNullOrWhiteSpace(service.ForegroundServiceType))
                {
                    result.Findings.Add(InFile(
                        entry.Value,
                        FindingSeverity.High,
                        "The service " + service.Name + " declares no android:foregroundServiceType."));
                }
                else if (!declaresForegroundPermission)
                {
                    result.Findings.Add(InFile(
                        entry.Value,
                        FindingSeverity.High,
                        "The service " + service.Name + " uses a foreground service type but the manifest does not request FOREGROUND_SERVICE."));
                }
            }
        }

        private void CheckServiceTypes(ControlResult result, List<KeyValuePair<AndroidService, string>> services, List<string> permissions)
        {
            const string TypePrefix = "FOREGROUND_SERVICE_";
            foreach (string permission in permissions)
            {
                if (!permission.StartsWith(TypePrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                string type = permission.Substring(TypePrefix.Length);
                bool found = services.Any(entry => HasType(entry.Key.ForegroundServiceType, type));

                if (!found)
                {
                    result.Findings.Add(At(
                        FindingSeverity.Medium,
                        "The manifest requests " + permission + " but no service declares the " + type.ToLowerInvariant() + " type.",
                        permission));
                }
            }
        }

        private void CollectServices(List<KeyValuePair<AndroidService, string>> services, List<string> permissions)
        {
            foreach (AndroidManifestDocument manifest in Scan.AndroidManifests)
            {
                foreach (AndroidService service in manifest.Services)
                {
                    services.Add(new KeyValuePair<AndroidService, string>(service, manifest.Path));
                }

                foreach (string permission in manifest.Permissions.Where(permission => !permissions.Contains(permission)))
                {
                    permissions.Add(permission);
                }
            }
        }
    }
}
