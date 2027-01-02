// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Checks that no secret is shipped in the app bundle, using the credential shapes that commonly leak into mobile
    /// projects.
    /// </summary>
    internal sealed class SharedSecretsCollector : AppStoreCollector
    {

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
                    if (!pattern.Pattern.CheckedIsMatch(file.Text))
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
}
