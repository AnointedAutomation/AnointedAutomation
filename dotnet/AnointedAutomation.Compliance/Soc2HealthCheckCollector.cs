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
    /// Passes when a service exposes a health or readiness endpoint, fails when it exposes endpoints without one, and
    /// does not apply when the checkout exposes no endpoint.
    /// </summary>
    internal sealed class Soc2HealthCheckCollector : Soc2Collector
    {
        /// <summary>
        /// The markers that show a health, readiness or liveness endpoint.
        /// </summary>
        private static readonly string[] HealthTokens =
        {
            "/health", "healthcheck", "health check", "health-check", "healthz", "readiness", "liveness",
            "actuator/health", "health status"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public Soc2HealthCheckCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on a health endpoint, fails on a service without one and is not applicable without endpoints.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? endpoint = FirstCodeOrConfigWith(EndpointTokens, out string? endpointToken);
            if (endpoint == null || endpointToken == null)
            {
                NotApplicable(result, "The checkout exposes no endpoint or route, so a health check does not apply to its code.");
                return;
            }

            ScannedFile? health = FirstCodeOrConfigWith(HealthTokens, out string? healthToken);
            if (health != null && healthToken != null)
            {
                Pass(
                    result,
                    "The service exposes a health or readiness endpoint ('" + healthToken + "').",
                    health.Path,
                    health.LineOf(healthToken));
                return;
            }

            Fail(result, InFile(
                endpoint.Path,
                endpoint.LineOf(endpointToken),
                FindingSeverity.Medium,
                "The service exposes an endpoint but no health or readiness endpoint, so a monitor cannot tell whether it is up."));
        }
    }
}
