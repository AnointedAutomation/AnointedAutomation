// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Checks that the app does not use private APIs or private frameworks.
    /// </summary>
    internal sealed class ApplePrivateApiCollector : AppStoreCollector
    {
        /// <summary>
        /// The tokens that show a private API or private framework is used.
        /// </summary>
        private static readonly string[] PrivateApiTokens =
        {
            "PrivateFrameworks", "NSClassFromString(@\"UI", "NSClassFromString(@\"_", "performSelector:@selector(_",
            "NSSelectorFromString(@\"_", "@selector(_", "class-dump"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public ApplePrivateApiCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "APPLE-PRIVATE-APIS";

        /// <summary>
        /// Reports each private API token it finds.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAppleProject)
            {
                NotApplicable(result, "No iOS app was detected: the checkout holds no Info.plist.");
                return;
            }

            foreach (string token in PrivateApiTokens)
            {
                if (!Scan.CodeContains(token))
                {
                    continue;
                }

                result.Findings.Add(At(
                    FindingSeverity.Critical,
                    "The app uses a private API or private framework: " + token + ".",
                    token));
            }

            if (result.Findings.Count > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            result.status = ControlStatus.Pass;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "scan",
                Description = "No private API or private framework token was found in the app's code.",
                FilePath = null,
                line = 0
            });
        }
    }
}
