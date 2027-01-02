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
    /// The base of the SOC 2 collectors that are not shared with another framework: it offers the token and file lookups
    /// the CC6 to C1 checks repeat.
    /// </summary>
    internal abstract class Soc2Collector : SharedCollector
    {
        /// <summary>
        /// The markers that show an endpoint or route exists.
        /// </summary>
        protected static readonly string[] EndpointTokens =
        {
            "[HttpGet", "[HttpPost", "[HttpPut", "[HttpDelete", "MapGet(", "MapPost(", "MapPut(", "MapDelete(",
            "app.get(", "app.post(", "router.get(", "router.post(", "@app.route", "@get(", "@post(", "@requestmapping",
            "httpTrigger", "[route(", "httplistener"
        };

        /// <summary>
        /// Creates a collector over one shared scan.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition of the control.</param>
        protected Soc2Collector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

    }
}
