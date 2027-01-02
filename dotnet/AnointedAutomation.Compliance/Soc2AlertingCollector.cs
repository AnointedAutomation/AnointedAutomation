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
    /// Passes when the checkout configures an alert route for security events and fails when nothing would page a
    /// person.
    /// </summary>
    internal sealed class Soc2AlertingCollector : Soc2Collector
    {
        /// <summary>
        /// The markers that show an alert reaches a monitored route.
        /// </summary>
        private static readonly string[] AlertTokens =
        {
            "pagerduty", "opsgenie", "alertmanager", "on-call", "oncall", "alerting", "alert route", "sentry",
            "datadog", "grafana", "incident.io", "notification channel", "slack webhook"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public Soc2AlertingCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on an alert route and fails when none is configured.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? alert = FirstCodeOrConfigWith(AlertTokens, out string? alertToken);
            if (alert != null && alertToken != null)
            {
                Pass(
                    result,
                    "An alert route for security events is configured ('" + alertToken + "').",
                    alert.Path,
                    alert.LineOf(alertToken));
                return;
            }

            Fail(result, AtFirstSource(
                FindingSeverity.High,
                "No alert route (PagerDuty, Opsgenie, Alertmanager, Sentry, an on-call hook or a notification channel) was found, so a security event would be logged and never seen."));
        }
    }
}
