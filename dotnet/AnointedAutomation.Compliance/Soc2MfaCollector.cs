// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.AuditFindingLimits;
using static AnointedAutomation.Utility.Text.TextSegments;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Passes when authentication is paired with a multi-factor marker, fails when authentication exists without one,
    /// and does not apply when the checkout configures no authentication at all.
    /// </summary>
    internal sealed class Soc2MfaCollector : Soc2Collector
    {
        /// <summary>
        /// The markers that show authentication is configured.
        /// </summary>
        private static readonly string[] AuthTokens =
        {
            "[authorize", "addauthentication", "useauthentication", "jwt", "oauth", "openidconnect", "passport",
            "@login_required", "isauthenticated", "verifytoken", "authenticationmiddleware"
        };

        /// <summary>
        /// The markers that show a second factor exists.
        /// </summary>
        private static readonly string[] MfaTokens =
        {
            "mfa", "2fa", "two-factor", "twofactor", "multi-factor", "multifactor", "totp", "authenticator", "webauthn",
            "one-time password", "one time password", "otp"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public Soc2MfaCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on a multi-factor marker, fails on authentication without one and is not applicable without
        /// authentication.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? auth = FirstCodeOrConfigWith(AuthTokens, out string? authToken);
            if (auth == null || authToken == null)
            {
                NotApplicable(result, "The checkout configures no authentication, so multi-factor authentication does not apply to its code.");
                return;
            }

            ScannedFile? mfa = FirstCodeOrConfigWith(MfaTokens, out string? mfaToken);
            if (mfa != null && mfaToken != null)
            {
                Pass(
                    result,
                    "Authentication is paired with a multi-factor marker ('" + mfaToken + "').",
                    mfa.Path,
                    mfa.LineOf(mfaToken));
                return;
            }

            Fail(result, InFile(
                auth.Path,
                auth.LineOf(authToken),
                FindingSeverity.High,
                "Authentication is configured but no multi-factor authentication marker (MFA, TOTP, WebAuthn, two-factor) was found, so a stolen password alone grants access."));
        }
    }
}
