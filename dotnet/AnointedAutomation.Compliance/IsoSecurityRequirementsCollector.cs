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
    /// Passes when the checkout exposes endpoints and validates the input they accept, fails when endpoints exist with
    /// no validation, and does not apply when nothing exposes an endpoint.
    /// </summary>
    internal sealed class IsoSecurityRequirementsCollector : SharedCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public IsoSecurityRequirementsCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on validation, fails on an endpoint without one, and is not applicable without endpoints.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? endpoint = FirstCodeOrConfigWith(IsoPracticeMarkers.EndpointTokens, out string? endpointToken);
            if (endpoint == null || endpointToken == null)
            {
                NotApplicable(result, "The checkout exposes no endpoint, so application security requirements do not apply to its code.");
                return;
            }

            ScannedFile? validation = FirstCodeOrConfigWith(IsoPracticeMarkers.ValidationTokens, out string? validationToken);
            if (validation != null && validationToken != null)
            {
                Pass(result, "The application validates the input it accepts ('" + validationToken + "').", validation.Path, validation.LineOf(validationToken));
                return;
            }

            Fail(result, InFile(
                endpoint.Path,
                endpoint.LineOf(endpointToken),
                FindingSeverity.High,
                "An endpoint is exposed but no input validation or application security requirement was found, so the application accepts input it never checked."));
        }
    }
}
