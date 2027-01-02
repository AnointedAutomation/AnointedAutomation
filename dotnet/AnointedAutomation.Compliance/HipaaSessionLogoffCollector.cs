// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Fails when authentication or session state exists with no expiry, and passes on an idle or token timeout.
    /// </summary>
    internal sealed class HipaaSessionLogoffCollector : SharedCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public HipaaSessionLogoffCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on an expiry, fails when a session has none and is not applicable without authentication.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? expiry = FirstNonTestCodeOrConfigWith(HipaaPracticeMarkers.SessionExpiryTokens, out string? expiryToken);
            if (expiry != null && expiryToken != null)
            {
                Pass(result, "A session or token lifetime is configured ('" + expiryToken + "').", expiry.Path, expiry.LineOf(expiryToken));
                return;
            }

            ScannedFile? authentication = FirstNonTestCodeOrConfigWith(HipaaPracticeMarkers.AuthenticationTokens, out string? authenticationToken);
            if (authentication == null || authenticationToken == null)
            {
                NotApplicable(result, "The checkout keeps no session, so automatic logoff does not apply to its code.");
                return;
            }

            Fail(result, InFile(
                authentication.Path,
                authentication.LineOf(authenticationToken),
                FindingSeverity.High,
                "Authentication or session state is configured but no idle timeout or token lifetime was found."));
        }
    }
}
