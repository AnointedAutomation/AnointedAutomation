// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// Checks that PrivacyInfo.xcprivacy is present and that every required-reason API category the code uses is
    /// declared with an allowed reason code.
    /// </summary>
    internal sealed class ApplePrivacyManifestCollector : AppStoreCollector
    {
        /// <summary>
        /// The reason codes Apple allows for each category.
        /// </summary>
        private static readonly Dictionary<string, string[]> AllowedReasons = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["NSPrivacyAccessedAPICategoryUserDefaults"] = new[] { "CA92.1", "1C8F.1", "AC6B.1" },
            ["NSPrivacyAccessedAPICategoryFileTimestamp"] = new[] { "C617.1", "3B52.1", "DDA9.1" },
            ["NSPrivacyAccessedAPICategorySystemBootTime"] = new[] { "35F9.1", "8FFB.1" },
            ["NSPrivacyAccessedAPICategoryDiskSpace"] = new[] { "E174.1", "85F4.1" },
            ["NSPrivacyAccessedAPICategoryActiveKeyboard"] = new[] { "3B52.1", "54BD.1" }
        };

        /// <summary>
        /// The required-reason API categories and the tokens that show each one is used.
        /// </summary>
        private static readonly KeyValuePair<string, string[]>[] RequiredReasonApis =
        {
            new KeyValuePair<string, string[]>(
                "NSPrivacyAccessedAPICategoryUserDefaults",
                new[] { "UserDefaults", "NSUserDefaults" }),
            new KeyValuePair<string, string[]>(
                "NSPrivacyAccessedAPICategoryFileTimestamp",
                new[] { "attributesOfItem", "fileModificationDate", "creationDate" }),
            new KeyValuePair<string, string[]>(
                "NSPrivacyAccessedAPICategorySystemBootTime",
                new[] { "systemUptime", "mach_absolute_time" }),
            new KeyValuePair<string, string[]>(
                "NSPrivacyAccessedAPICategoryDiskSpace",
                new[] { "availableCapacity", "volumeAvailableCapacity" }),
            new KeyValuePair<string, string[]>(
                "NSPrivacyAccessedAPICategoryActiveKeyboard",
                new[] { "activeInputModes" })
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public ApplePrivacyManifestCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "APPLE-PRIVACY-MANIFEST";

        /// <summary>
        /// Compares the required-reason APIs used in code with the categories declared in the privacy manifest.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAppleProject)
            {
                NotApplicable(result, "No iOS app was detected: the checkout holds no Info.plist.");
                return;
            }

            List<KeyValuePair<string, string>> used = UsedCategories();
            if (Scan.PrivacyManifests.Count == 0)
            {
                FlagMissingManifest(result, used);
                return;
            }

            Dictionary<string, List<string>> declared = DeclaredCategories();
            CheckReasons(result, used, declared);

            foreach (KeyValuePair<string, List<string>> declaration in declared.Where(declaration => AllowedReasons.ContainsKey(declaration.Key) && !Used(used, declaration.Key)))
            {
                result.Findings.Add(At(
                    FindingSeverity.Low,
                    "The privacy manifest declares " + declaration.Key + " but the code uses no API in that category.",
                    null));
            }

            if (result.Findings.Count == 0)
            {
                result.status = ControlStatus.Pass;
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "privacy-manifest",
                    Description = "The privacy manifest is present and declares every required-reason API category in use.",
                    FilePath = Scan.PrivacyManifests[0].Path,
                    line = 0
                });
                return;
            }

            result.status = HasSeriousFinding(result) ? ControlStatus.Fail : ControlStatus.Partial;
        }

        private void CheckReasons(ControlResult result, List<KeyValuePair<string, string>> used, Dictionary<string, List<string>> declared)
        {
            foreach (KeyValuePair<string, string> category in used)
            {
                if (!declared.ContainsKey(category.Key))
                {
                    result.Findings.Add(At(
                        FindingSeverity.High,
                        "The code uses " + category.Key + " through " + category.Value + " but the privacy manifest does not declare it.",
                        category.Value));
                    continue;
                }

                List<string> reasons = declared[category.Key];
                if (reasons.Count == 0)
                {
                    result.Findings.Add(At(
                        FindingSeverity.High,
                        "The privacy manifest declares " + category.Key + " without a reason code.",
                        category.Value));
                    continue;
                }

                bool allowed = reasons.Any(reason => Array.IndexOf(AllowedReasons[category.Key], reason) >= 0);

                if (!allowed)
                {
                    result.Findings.Add(At(
                        FindingSeverity.Medium,
                        "The privacy manifest declares " + category.Key + " with no reason code Apple allows for it.",
                        category.Value));
                }
            }
        }

        /// <summary>
        /// Reads the declared categories and reason codes from every privacy manifest.
        /// </summary>
        /// <returns>Each declared category with its reason codes.</returns>
        private Dictionary<string, List<string>> DeclaredCategories()
        {
            Dictionary<string, List<string>> declared = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (PlistDocument manifest in Scan.PrivacyManifests)
            {
                foreach (PlistDocument entry in manifest.GetDictionaryArray("NSPrivacyAccessedAPITypes"))
                {
                    string? category = entry.GetString("NSPrivacyAccessedAPIType");
                    if (string.IsNullOrWhiteSpace(category))
                    {
                        continue;
                    }

                    if (!declared.ContainsKey(category))
                    {
                        declared[category] = new List<string>();
                    }

                    foreach (string reason in entry.GetStringArray("NSPrivacyAccessedAPITypeReasons"))
                    {
                        declared[category].Add(reason);
                    }
                }
            }

            return declared;
        }

        private void FlagMissingManifest(ControlResult result, List<KeyValuePair<string, string>> used)
        {
            result.status = ControlStatus.Fail;
            result.Findings.Add(At(
                FindingSeverity.High,
                "No PrivacyInfo.xcprivacy privacy manifest was found.",
                used.Count > 0 ? used[0].Value : null));
            if (used.Count > 0)
            {
                List<string> categories = new List<string>();
                foreach (KeyValuePair<string, string> category in used)
                {
                    categories.Add(category.Key);
                }

                result.Findings.Add(At(
                    FindingSeverity.High,
                    "The code uses required-reason APIs but there is no manifest to declare: " + string.Join(", ", categories) + ".",
                    used[0].Value));
            }
        }

        /// <summary>
        /// Tells whether a result holds a High or Critical finding.
        /// </summary>
        /// <param name="result">The result to inspect.</param>
        /// <returns>True when a serious finding is present.</returns>
        private static bool HasSeriousFinding(ControlResult result)
        {
            return result.Findings.Any(finding => finding.severity == FindingSeverity.High || finding.severity == FindingSeverity.Critical);
        }

        /// <summary>
        /// Tells whether a category is in the used list.
        /// </summary>
        /// <param name="used">The categories in use.</param>
        /// <param name="category">The category to look for.</param>
        /// <returns>True when the category is used.</returns>
        private static bool Used(List<KeyValuePair<string, string>> used, string category)
        {
            return used.Any(entry => string.Equals(entry.Key, category, StringComparison.Ordinal));
        }

        /// <summary>
        /// Lists the required-reason API categories the code uses, each with the token that proved it.
        /// </summary>
        /// <returns>The categories in use.</returns>
        private List<KeyValuePair<string, string>> UsedCategories()
        {
            List<KeyValuePair<string, string>> used = new List<KeyValuePair<string, string>>();
            foreach (KeyValuePair<string, string[]> api in RequiredReasonApis)
            {
                string? token = api.Value.FirstOrDefault(token => Scan.CodeContains(token));
                if (!ReferenceEquals(token, null))
                {
                    used.Add(new KeyValuePair<string, string>(api.Key, token));
                }
            }

            return used;
        }
    }
}
