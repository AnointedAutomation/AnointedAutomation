// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.ManifestTypes;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Checks that the Families policy flags are set when the app may target children.
    /// </summary>
    internal sealed class GoogleFamiliesCollector : AppStoreCollector
    {
        /// <summary>
        /// The tokens that show the child-directed ad flag is set.
        /// </summary>
        private static readonly string[] ChildDirectedTokens =
        {
            "tagForChildDirectedTreatment", "setTagForChildDirectedTreatment", "ALLOW_KIDS_APPS"
        };

        /// <summary>
        /// The tokens that suggest the app may be used by children.
        /// </summary>
        private static readonly string[] ChildSignals =
        {
            "kids", "children", "childDirected", "tagForChildDirectedTreatment", "setTagForUnderAgeOfConsent",
            "targetAudience", "ALLOW_KIDS_APPS", "isChildDirected"
        };

        /// <summary>
        /// The tokens that show the under-age consent flag is set.
        /// </summary>
        private static readonly string[] UnderAgeTokens =
        {
            "tagForUnderAgeOfConsent", "setTagForUnderAgeOfConsent"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public GoogleFamiliesCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GOOGLE-FAMILIES";

        /// <summary>
        /// Requires both Families flags when the app may reach children.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAndroidProject)
            {
                NotApplicable(result, "No Android app was detected: the checkout holds no AndroidManifest.xml.");
                return;
            }

            if (!Scan.ContainsAny(ChildSignals))
            {
                NotApplicable(result, "No signal that the app may target children was found.");
                return;
            }

            bool childDirected = Scan.ContainsAny(ChildDirectedTokens);
            bool underAge = Scan.ContainsAny(UnderAgeTokens);
            bool ads = Scan.ContainsAny("GoogleMobileAds", "AdView", "play-services-ads", "com.google.android.gms.ads");

            if (!childDirected)
            {
                result.Findings.Add(At(
                    ads ? FindingSeverity.Critical : FindingSeverity.High,
                    "The app may target children but does not set tagForChildDirectedTreatment on its ad requests.",
                    "kids"));
            }

            if (!underAge)
            {
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "The app may target children but does not set tagForUnderAgeOfConsent.",
                    "kids"));
            }

            if (result.Findings.Count > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            EvidenceItem adFlagsEvidence = new EvidenceItem
            {
                Kind = "source",
                Description = "The Families ad flags are set in code.",
                line = 0
            };

            ScannedFile? adFlagsFile = Scan.FirstCodeFileContainingAny(ChildDirectedTokens);
            if (adFlagsFile != null)
            {
                adFlagsEvidence.FilePath = adFlagsFile.Path;
            }

            result.status = ControlStatus.NeedsHumanEvidence;
            result.Evidence.Add(adFlagsEvidence);
            result.HumanEvidenceChecklist.Add("Complete the Play Console content rating questionnaire and the Designed for Families declaration.");
            result.HumanEvidenceChecklist.Add("Confirm the store listing and screenshots suit the declared audience.");
        }
    }
}
