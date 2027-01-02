// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.ManifestTypes;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Checks that the target API level meets the current Google Play requirement.
    /// </summary>
    internal sealed class GoogleTargetApiCollector : AppStoreCollector
    {
        private const string TargetSdkKey = "targetSdk";

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public GoogleTargetApiCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GOOGLE-TARGET-API";

        /// <summary>
        /// Reads the declared target SDK and compares it with the Play requirement.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAndroidProject)
            {
                NotApplicable(result, "No Android app was detected: the checkout holds no AndroidManifest.xml.");
                return;
            }

            int? target = Scan.TargetSdkVersion();
            if (!target.HasValue)
            {
                result.status = ControlStatus.Fail;
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "The target API level could not be read from AndroidManifest.xml or the Gradle files.",
                    TargetSdkKey));
                return;
            }

            if (target.Value < AppStoreAuditor.RequiredTargetApiLevel)
            {
                result.status = ControlStatus.Fail;
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "targetSdkVersion is " + target.Value + " but Google Play requires at least " + AppStoreAuditor.RequiredTargetApiLevel + ".",
                    TargetSdkKey));
                return;
            }

            result.status = ControlStatus.Pass;
            ScannedFile? source = Scan.FirstFileContaining(TargetSdkKey);
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "build",
                Description = "The app targets API level " + target.Value + ".",
                FilePath = source == null ? null : source.Path,
                line = source == null ? 0 : source.LineOf(TargetSdkKey)
            });
        }
    }
}
