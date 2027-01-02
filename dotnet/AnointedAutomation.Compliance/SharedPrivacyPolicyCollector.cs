// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// Checks that a privacy policy URL is present in the app's code or configuration. Reachability and the store
    /// console entry can only be confirmed by a person, so a found URL is reported as human evidence.
    /// </summary>
    internal sealed class SharedPrivacyPolicyCollector : AppStoreCollector
    {
        /// <summary>
        /// Matches a web address.
        /// </summary>
        private static readonly Regex UrlPattern = new Regex(@"https?://[^\s""'<>)\(\]]+", RegexOptions.IgnoreCase, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        /// <param name="profile">The store the control belongs to.</param>
        public SharedPrivacyPolicyCollector(MobileProjectScan scan, StoreDataInventory inventory, AppStoreProfile profile)
            : base(scan, inventory, profile)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "APPSTORE-PRIVACY-POLICY";

        /// <summary>
        /// Finds a privacy URL and asks a person to confirm it is reachable and entered in the console.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!PlatformPresent())
            {
                NotApplicable(result, "No app project for this store was detected.");
                return;
            }

            ScannedFile? source = FindPolicyUrl();
            if (source == null)
            {
                result.status = ControlStatus.Fail;
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "No privacy policy URL was found in the app's code or configuration.",
                    null));
                return;
            }

            result.status = ControlStatus.NeedsHumanEvidence;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "url",
                Description = "A privacy policy URL is referenced by the project.",
                FilePath = source.Path,
                line = source.LineOf("http")
            });
            result.HumanEvidenceChecklist.Add("Open the privacy policy URL from the app and confirm it loads without a sign-in.");
            result.HumanEvidenceChecklist.Add("Enter the same URL in App Store Connect and Play Console.");
        }

        /// <summary>
        /// Finds the first file holding a web address whose path names a privacy policy.
        /// </summary>
        /// <returns>The file, or null when no privacy URL was found.</returns>
        private ScannedFile? FindPolicyUrl()
        {
            return Scan.Files.FirstOrDefault(file => UrlPattern.ReadMatches(file.Text)
                .Any(match => match.Value.IndexOf("privacy", StringComparison.OrdinalIgnoreCase) >= 0));
        }

        /// <summary>
        /// Tells whether the checkout holds a project for this store.
        /// </summary>
        /// <returns>True when the platform project is present.</returns>
        private bool PlatformPresent()
        {
            return Profile == AppStoreProfile.Apple ? Scan.HasAppleProject : Scan.HasAndroidProject;
        }
    }
}
