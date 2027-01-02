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
    /// Passes when endpoints are guarded by a role, permission or policy check, fails when they are only authenticated
    /// and does not apply when the checkout exposes no endpoint or is a library that ships no deployment artifact, whose
    /// consuming application owns the guards.
    /// </summary>
    internal sealed class Soc2LeastPrivilegeCollector : Soc2Collector
    {
        /// <summary>
        /// The authorization attributes and route guards that narrow an endpoint to a role, permission or policy rather
        /// than any signed-in user. Each is the guard itself, never a bare word such as policy or scope that a CORS policy
        /// or a dependency injection scope also carries.
        /// </summary>
        private static readonly string[] RoleTokens =
        {
            "[authorize(roles", "[authorize(policy", "requireauthorization(\"", "requirerole(", "requireclaim(",
            "requireassertion(", "isinrole(", "hasrole(", "hasanyrole(", "hasauthority(", "hasanyauthority(",
            "haspermission(", "requirepermission(", "@preauthorize", "@rolesallowed", "@secured(", "@permission_required",
            "permission_classes", "@roles_required", "@roles_accepted"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public Soc2LeastPrivilegeCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on a role or policy check, fails on an endpoint without one and is not applicable without endpoints.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? endpoint = FirstCodeOrConfigWith(EndpointTokens, out string? endpointToken);
            if (endpoint == null || endpointToken == null)
            {
                NotApplicable(result, "The checkout exposes no endpoint or route, so least privilege does not apply to its code.");
                return;
            }

            ScannedFile? role = FirstCodeOrConfigWith(RoleTokens, out string? roleToken);
            if (role != null && roleToken != null)
            {
                Pass(
                    result,
                    "Access is narrowed by a role, permission or policy check ('" + roleToken + "').",
                    role.Path,
                    role.LineOf(roleToken));
                return;
            }

            // A library ships route registrations that the consuming application mounts, so the deployed application is
            // what decides who may call them: least privilege belongs to the checkout that runs the endpoints, not to the
            // package that offers them. A checkout with a deployment artifact is still held to it.
            if (LibraryScope.IsLibrary(Scan.Context, Scan.Files))
            {
                NotApplicable(
                    result,
                    "This checkout ships packages and declares no hosted service, so it is a library: the endpoints it "
                    + "registers are mounted and guarded by the application that consumes it, so the role check belongs to "
                    + "that application. Audit the deployed application's checkout, or add its deployment artifact here, to "
                    + "have the endpoint guards checked.");
                return;
            }

            Fail(result, InFile(
                endpoint.Path,
                endpoint.LineOf(endpointToken),
                FindingSeverity.High,
                "An endpoint is exposed but no role, permission or policy check was found, so every authenticated caller reaches every action."));
        }
    }
}
