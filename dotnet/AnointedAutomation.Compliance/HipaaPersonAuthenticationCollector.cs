// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Fails when authentication is configured but nothing verifies a credential, and passes on a verified factor.
    /// </summary>
    internal sealed class HipaaPersonAuthenticationCollector : SharedCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public HipaaPersonAuthenticationCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on a credential check, fails on authentication without one and is not applicable without authentication.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? authentication = FirstNonTestCodeOrConfigWith(HipaaPracticeMarkers.AuthenticationTokens, out string? authenticationToken);
            if (authentication == null || authenticationToken == null)
            {
                NotApplicable(result, "The checkout authenticates nothing, so person or entity authentication does not apply to its code.");
                return;
            }

            ScannedFile? verification = FirstNonTestCodeOrConfigWith(HipaaPracticeMarkers.CredentialVerificationTokens, out string? verificationToken);
            if (verification != null && verificationToken != null)
            {
                Pass(result, "The checkout verifies a credential ('" + verificationToken + "').", verification.Path, verification.LineOf(verificationToken));
                return;
            }

            Fail(result, InFile(
                authentication.Path,
                authentication.LineOf(authenticationToken),
                FindingSeverity.High,
                "Authentication is configured but no credential verification (a password hash, a key check or a second factor) was found."));
        }
    }
}
