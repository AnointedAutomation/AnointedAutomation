// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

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
            foreach (ScannedFile file in Scan.Files)
            {
                foreach (Match match in UrlPattern.Matches(file.Text))
                {
                    if (match.Value.IndexOf("privacy", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return file;
                    }
                }
            }

            return null;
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

    /// <summary>
    /// Checks that no secret is shipped in the app bundle, using the credential shapes that commonly leak into mobile
    /// projects.
    /// </summary>
    internal sealed class SharedSecretsCollector : AppStoreCollector
    {
        /// <summary>
        /// The maximum number of findings one control reports, so a vendored folder of test fixtures cannot flood the
        /// report. One summary finding follows when the cap is reached.
        /// </summary>
        private const int MaxFindings = 25;

        /// <summary>
        /// The credential shapes the scan looks for, each with the name used in the finding.
        /// </summary>
        private static readonly SecretPattern[] Patterns =
        {
            new SecretPattern("a Google API key", new Regex(@"AIza[0-9A-Za-z_\-]{35}", System.Text.RegularExpressions.RegexOptions.None, System.TimeSpan.FromSeconds(2))),
            new SecretPattern("an AWS access key", new Regex(@"AKIA[0-9A-Z]{16}", System.Text.RegularExpressions.RegexOptions.None, System.TimeSpan.FromSeconds(2))),
            new SecretPattern("a Stripe live secret key", new Regex(@"sk_live_[0-9A-Za-z]{16,}", System.Text.RegularExpressions.RegexOptions.None, System.TimeSpan.FromSeconds(2))),
            new SecretPattern("a private key", new Regex(@"-----BEGIN (RSA |EC |OPENSSH )?PRIVATE KEY-----", System.Text.RegularExpressions.RegexOptions.None, System.TimeSpan.FromSeconds(2))),
            new SecretPattern("a client secret", new Regex(@"client_secret\s*[=:]\s*[""'][^""']{8,}[""']", RegexOptions.IgnoreCase, System.TimeSpan.FromSeconds(2)))
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        /// <param name="profile">The store the control belongs to.</param>
        public SharedSecretsCollector(MobileProjectScan scan, StoreDataInventory inventory, AppStoreProfile profile)
            : base(scan, inventory, profile)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "APPSTORE-SECRETS";

        /// <summary>
        /// Reports each credential shape found in the scanned files.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!PlatformPresent())
            {
                NotApplicable(result, "No app project for this store was detected.");
                return;
            }

            int total = 0;
            foreach (ScannedFile file in Scan.Files)
            {
                foreach (SecretPattern pattern in Patterns)
                {
                    if (!pattern.Pattern.IsMatch(file.Text))
                    {
                        continue;
                    }

                    total++;
                    if (result.Findings.Count >= MaxFindings)
                    {
                        continue;
                    }

                    result.Findings.Add(new Finding
                    {
                        RuleId = ControlId,
                        severity = FindingSeverity.Critical,
                        Message = "The bundle appears to contain " + pattern.Label + ".",
                        Remediation = Definition.Remediation,
                        FilePath = file.Path,
                        line = file.LineOf(pattern.MatchToken)
                    });
                }
            }

            if (total > MaxFindings)
            {
                result.Findings.Add(At(
                    FindingSeverity.Critical,
                    "The scan stopped listing secrets after " + MaxFindings + "; " + (total - MaxFindings) + " more match(es) were found.",
                    null));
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
                Description = "No credential pattern was found in the " + Scan.Files.Count + " scanned file(s).",
                FilePath = null,
                line = 0
            });
        }

        /// <summary>
        /// Tells whether the checkout holds a project for this store.
        /// </summary>
        /// <returns>True when the platform project is present.</returns>
        private bool PlatformPresent()
        {
            return Profile == AppStoreProfile.Apple ? Scan.HasAppleProject : Scan.HasAndroidProject;
        }

        /// <summary>
        /// One credential pattern.
        /// </summary>
        private sealed class SecretPattern
        {
            /// <summary>
            /// Creates a pattern.
            /// </summary>
            /// <param name="label">The name used in the finding.</param>
            /// <param name="pattern">The regular expression.</param>
            public SecretPattern(string label, Regex pattern)
            {
                Label = label;
                Pattern = pattern;
            }

            /// <summary>
            /// The name used in the finding.
            /// </summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public string Label { get; }

            /// <summary>
            /// The token used to locate the match's line.
            /// </summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(2)]
            public string MatchToken => Label switch
            {
                "a Google API key" => "AIza",
                "an AWS access key" => "AKIA",
                "a Stripe live secret key" => "sk_live_",
                "a private key" => "-----BEGIN",
                _ => "client_secret"
            };

            /// <summary>
            /// The regular expression.
            /// </summary>
            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public Regex Pattern { get; }
        }
    }

    /// <summary>
    /// Inventories the third-party SDKs and their data collection, so the App Privacy label and Data safety form can
    /// disclose them. The disclosure itself happens in the store console.
    /// </summary>
    internal sealed class SharedSdkInventoryCollector : AppStoreCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        /// <param name="profile">The store the control belongs to.</param>
        public SharedSdkInventoryCollector(MobileProjectScan scan, StoreDataInventory inventory, AppStoreProfile profile)
            : base(scan, inventory, profile)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "APPSTORE-SDK-INVENTORY";

        /// <summary>
        /// Reports each SDK and its data collection, and asks a person to disclose them.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            bool present = Profile == AppStoreProfile.Apple ? Scan.HasAppleProject : Scan.HasAndroidProject;
            if (!present)
            {
                NotApplicable(result, "No app project for this store was detected.");
                return;
            }

            if (Inventory.Sdks.Count == 0)
            {
                result.status = ControlStatus.Pass;
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "scan",
                    Description = "No known third-party SDK was found in the dependency manifests or source.",
                    FilePath = null,
                    line = 0
                });
                return;
            }

            result.status = ControlStatus.NeedsHumanEvidence;
            foreach (DetectedSdk sdk in Inventory.Sdks)
            {
                List<string> roles = new List<string>();
                if (sdk.Analytics)
                {
                    roles.Add("analytics");
                }

                if (sdk.CrashReporting)
                {
                    roles.Add("crash reporting");
                }

                if (sdk.Advertising)
                {
                    roles.Add("advertising");
                }

                string role = roles.Count == 0 ? "other" : string.Join(" and ", roles);
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "sdk",
                    Description = sdk.Name + " (" + role + ") collects " + sdk.Signals.Count + " detected data type(s).",
                    FilePath = null,
                    line = 0
                });

                if (sdk.Analytics || sdk.CrashReporting)
                {
                    result.HumanEvidenceChecklist.Add("Disclose " + sdk.Name + " and its " + role + " data in the privacy label and Data safety form.");
                }
            }

            result.HumanEvidenceChecklist.Add("Confirm the SDK inventory against the resolved dependency lock files, not only direct dependencies.");
        }
    }
}
