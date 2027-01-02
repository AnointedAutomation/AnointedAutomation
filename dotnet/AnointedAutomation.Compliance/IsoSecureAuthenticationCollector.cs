// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.AuditFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Fails when a stored credential is compared as plain text, passes when strong authentication is configured, asks
    /// for a review when authentication exists without one, and does not apply when nothing authenticates.
    /// </summary>
    internal sealed class IsoSecureAuthenticationCollector : SharedCollector
    {

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public IsoSecureAuthenticationCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports plaintext credential comparisons, then a missing strong factor, then a pass.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            CheckComparisons(result);

            if (result.Findings.Count > 0)
            {
                return;
            }

            ScannedFile? strong = FirstNonTestWith(IsoPracticeMarkers.StrongAuthenticationTokens, out string? strongToken);
            if (strong != null && strongToken != null)
            {
                Pass(result, "Authentication uses a strong factor or a key derivation function ('" + strongToken + "').", strong.Path, strong.LineOf(strongToken));
                return;
            }

            ScannedFile? authentication = FirstNonTestWith(IsoPracticeMarkers.AuthenticationTokens, out string? authenticationToken);
            if (authentication == null || authenticationToken == null)
            {
                NotApplicable(result, "The checkout authenticates nothing, so secure authentication does not apply to its code.");
                return;
            }

            Partial(result, InFile(
                authentication.Path,
                authentication.LineOf(authenticationToken),
                FindingSeverity.Medium,
                "Authentication is configured but no strong-authentication marker (PKCE, MFA, TOTP, WebAuthn or a key derivation function) was found."));
        }

        private void CheckComparisons(ControlResult result)
        {
            int reported = 0;
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length && reported < MaxFindings; i++)
                {
                    if (IsCodeComment(lines[i]))
                    {
                        continue;
                    }

                    if (!IsoPracticeMarkers.PlaintextCredentialComparison.CheckedIsMatch(lines[i]))
                    {
                        continue;
                    }

                    result.status = ControlStatus.Fail;
                    result.Findings.Add(InFile(
                        file.Path,
                        i + 1,
                        FindingSeverity.Critical,
                        "A credential is compared as plain text, so the stored value is readable and the comparison leaks its length; store and verify a key derivation function instead."));
                    reported++;
                }
            }
        }

        /// <summary>
        /// Finds the first source or configuration file outside a test harness that contains one of the tokens, so a test
        /// helper that proves a comparison cannot make the checkout look as if it authenticates.
        /// </summary>
        /// <param name="tokens">The tokens to look for.</param>
        /// <param name="token">The token found in the file, or null.</param>
        /// <returns>The file, or null.</returns>
        private ScannedFile? FirstNonTestWith(string[] tokens, out string? token)
        {
            foreach (ScannedFile file in Scan.CodeOrConfigFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                token = FirstTokenIn(file, tokens);
                if (token != null)
                {
                    return file;
                }
            }

            token = null;
            return null;
        }
    }
}
