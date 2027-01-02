// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Fails when source or configuration carries what looks like a hardcoded credential. The value is never echoed in
    /// the finding, so the report itself cannot leak the secret.
    /// </summary>
    internal sealed class SharedCredentialCollector : SharedCollector
    {

        /// <summary>
        /// Matches a credential-shaped assignment.
        /// </summary>
        private static readonly Regex CredentialPattern = new Regex(
            @"(password|passwd|pwd|secret|api[_-]?key|apikey|access[_-]?token|auth[_-]?token|client[_-]?secret|private[_-]?key)[""']?\s*[:=]\s*[""'](?<value>[^""'\r\n]{8,})[""']",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// The patterns a whole value must match to be a placeholder or a reference, not a secret. Each is anchored, so a
        /// real secret that merely contains a word such as "sample" or a "$" is still reported.
        /// </summary>
        private static readonly Regex[] SafeValuePatterns =
        {
            new Regex(@"^\$\{?[A-Za-z_][\w.:-]*\}?$", RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2)),
            new Regex(@"^\$\([^)]*\)$", RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2)),
            new Regex(@"^\{\{[^{}]*\}\}$", RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2)),
            new Regex(@"^\{[^{}]*\}$", RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2)),
            new Regex(@"^<[^<>]*>$", RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2)),
            new Regex(@"^%[^%]+%$", RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2)),
            new Regex(@"^(process\.env|os\.environ|System\.Environment|Environment\.GetEnvironmentVariable|getenv|env)\b", RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2)),
            new Regex(@"^[x*]+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2)),
            new Regex(@"^(changeme|change[-_ ]me|example|placeholder|todo|redacted|none|null|dummy|sample|test-only)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2)),
            new Regex(@"^(your|replace|example|sample|dummy|placeholder|test-only)[-_ ][A-Za-z0-9_ -]*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2))
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public SharedCredentialCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports every credential-shaped literal that is not a placeholder or an environment reference, in product
        /// source only: a test fixture may carry the very literal the check prohibits.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            int reported = 0;
            foreach (ScannedFile file in Scan.CodeOrConfigFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length && reported < MaxFindings; i++)
                {
                    if (IsComment(lines[i]))
                    {
                        continue;
                    }

                    Match match = CredentialPattern.CheckedMatch(lines[i]);
                    if (!match.Success || IsSafe(match.Groups["value"].Value))
                    {
                        continue;
                    }

                    result.status = ControlStatus.Fail;
                    result.Findings.Add(InFile(
                        file.Path,
                        i + 1,
                        FindingSeverity.Critical,
                        "The line assigns what looks like a credential literal; the value is not repeated here. Read it from a secret store or an environment variable instead."));
                    reported++;
                }
            }

            if (result.Findings.Count == 0)
            {
                Pass(result, "No hardcoded credential was found in source or configuration.");
            }
        }

        /// <summary>
        /// Tells whether the whole matched value is a placeholder or an environment reference.
        /// </summary>
        /// <param name="value">The matched value.</param>
        /// <returns>True when the value is not a real secret.</returns>
        private static bool IsSafe(string value)
        {
            return SafeValuePatterns.Any(pattern => pattern.CheckedIsMatch(value));
        }
    }
}
