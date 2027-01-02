// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Passes when the checkout authenticates and authorizes its endpoints, fails when endpoints exist without an access
    /// control, and does not apply when there is nothing to protect.
    /// </summary>
    internal sealed class SharedAccessControlCollector : SharedCollector
    {
        /// <summary>
        /// The markers that show an authentication or authorization control exists.
        /// </summary>
        private static readonly string[] AuthTokens =
        {
            "[authorize", "addauthentication", "addauthorization", "requireauthenticateduser", "useauthentication",
            "useauthorization", "authenticationmiddleware", "jwt", "oauth", "openidconnect", "passport", "@login_required",
            "isauthenticated", "verifytoken", "requirerole", "requirepermission", "authguard", "authorizationheader"
        };

        /// <summary>
        /// The markers that show an endpoint or route exists.
        /// </summary>
        private static readonly string[] EndpointTokens =
        {
            "[HttpGet", "[HttpPost", "[HttpPut", "[HttpDelete", "MapGet(", "MapPost(", "MapPut(", "MapDelete(",
            "app.get(", "app.post(", "router.get(", "router.post(", "@app.route", "@get(", "@post(", "@requestmapping",
            "httpTrigger", "[route(", "httplistener"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public SharedAccessControlCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on an access control, fails on an unguarded endpoint and is not applicable without endpoints.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? endpoint = null;
            string? endpointToken = null;
            foreach (string token in EndpointTokens)
            {
                endpoint = Scan.FirstCodeOrConfigContaining(token);
                if (endpoint != null)
                {
                    endpointToken = token;
                    break;
                }
            }

            if (endpoint == null || endpointToken == null)
            {
                NotApplicable(result, "The checkout exposes no endpoint or route, so access control does not apply to its code.");
                return;
            }

            foreach (string token in AuthTokens)
            {
                ScannedFile? file = Scan.FirstCodeOrConfigContaining(token);
                if (file != null)
                {
                    Pass(result, "An authentication or authorization control was found ('" + token + "').", file.Path, file.LineOf(token));
                    return;
                }
            }

            Fail(result, InFile(
                endpoint.Path,
                endpoint.LineOf(endpointToken),
                FindingSeverity.Critical,
                "An endpoint is exposed but no authentication or authorization control was found in the checkout."));
        }
    }
}
