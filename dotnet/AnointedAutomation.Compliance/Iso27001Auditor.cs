// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// Runs the ISO/IEC 27001:2022 Annex A readiness audit over one checkout. It reads the checkout's code and
    /// configuration only: passing is a readiness signal, not a certification, and the documents code cannot prove stay
    /// human evidence.
    /// </summary>
    public static class Iso27001Auditor
    {
        /// <summary>
        /// Audits a checkout against the ISO/IEC 27001 controls in <see cref="Iso27001ControlCatalog"/>.
        /// </summary>
        /// <param name="context">The checkout to inspect.</param>
        /// <param name="toolVersion">The version of the tool producing the run.</param>
        /// <returns>
        /// One validated <see cref="ComplianceRun"/> with the <see cref="ComplianceFramework.Iso27001"/> framework and
        /// one <see cref="ControlResult"/> per control in <see cref="Iso27001ControlCatalog"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> or <paramref name="toolVersion"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="toolVersion"/> is empty.</exception>
        /// <exception cref="InvalidOperationException">The run is not consistent.</exception>
        public static ComplianceRun Audit(CollectorContext context, string toolVersion)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (toolVersion == null)
            {
                throw new ArgumentNullException(nameof(toolVersion));
            }

            if (toolVersion.Trim().Length == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(toolVersion), "An ISO 27001 audit needs a tool version.");
            }

            SharedEvidenceScan scan = SharedEvidenceScan.Load(context);
            return FrameworkAudit.Run(
                ComplianceFramework.Iso27001,
                "iso27001",
                Iso27001ControlCatalog.All,
                CreateCollectors(scan),
                context,
                toolVersion);
        }

        /// <summary>
        /// Creates the collectors for one checkout, in catalog order.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <returns>The collectors.</returns>
        internal static IReadOnlyList<IComplianceCollector> CreateCollectors(SharedEvidenceScan scan)
        {
            return new List<IComplianceCollector>
            {
                new SharedAccessControlCollector(scan, Definition("ISO27001-A.5.15-ACCESS-CONTROL")),
                new SharedCredentialCollector(scan, Definition("ISO27001-A.5.17-AUTHENTICATION")),
                new SharedEncryptionAtRestCollector(scan, Definition("ISO27001-A.8.24-ENCRYPTION-AT-REST")),
                new SharedEncryptionInTransitCollector(scan, Definition("ISO27001-A.8.24-ENCRYPTION-IN-TRANSIT")),
                new SharedAuditLoggingCollector(scan, Definition("ISO27001-A.8.15-LOGGING")),
                new HumanEvidenceCollector(
                    scan,
                    Definition("ISO27001-A.8.16-MONITORING"),
                    new[] { "monitor", "alert", "prometheus", "grafana", "datadog", "sentry", "pagerduty" },
                    new[]
                    {
                        "Attach the monitoring and alerting configuration and the route an alert takes.",
                        "Attach the record that monitored activity is reviewed, with the reviewer and the cadence.",
                        "Attach the last review of false positives and missed alerts."
                    }),
                new SharedBackupCollector(scan, Definition("ISO27001-A.8.13-BACKUP")),
                new SharedDependencyVulnerabilityCollector(scan, Definition("ISO27001-A.8.8-DEPENDENCY-VULNERABILITIES")),
                new SharedRetentionDeletionCollector(scan, Definition("ISO27001-A.8.10-INFORMATION-DELETION")),
                new SharedDataInventoryCollector(scan, Definition("ISO27001-A.5.34-PRIVACY")),
                new HumanEvidenceCollector(
                    scan,
                    Definition("ISO27001-A.5.24-INCIDENT-MANAGEMENT"),
                    new[] { "incident response", "incident-response", "runbook", "postmortem", "security incident" },
                    new[]
                    {
                        "Attach the incident management procedure and the escalation path.",
                        "Attach the incident register for the period, or the record that no incident occurred.",
                        "Attach the post-incident review and the corrective actions it produced."
                    }),
                new HumanEvidenceCollector(
                    scan,
                    Definition("ISO27001-A.5.1-POLICIES"),
                    new[] { "information security policy", "security policy", "security-policy", "isms" },
                    new[]
                    {
                        "Attach the approved information security policy and the approval record.",
                        "Attach the record that staff acknowledged the policy.",
                        "Attach the schedule and the record of the last policy review."
                    }),
                new HumanEvidenceCollector(
                    scan,
                    Definition("ISO27001-A.6.3-TRAINING"),
                    new[] { "security awareness", "security-awareness", "training" },
                    new[]
                    {
                        "Attach the security awareness and training content and the completion record for the period.",
                        "Attach the onboarding training record for new staff.",
                        "Attach the schedule and the record of the last training refresh."
                    }),
                new HumanEvidenceCollector(
                    scan,
                    Definition("ISO27001-A.7.4-PHYSICAL-SECURITY"),
                    new[] { "physical security", "physical-security", "facility", "badge", "cctv" },
                    new[]
                    {
                        "Attach the physical security controls and the facility access records.",
                        "Attach the equipment and media handling procedure, including disposal.",
                        "Attach the monitoring evidence, such as camera or alarm logs, for the period."
                    }),
                new HumanEvidenceCollector(
                    scan,
                    Definition("ISO27001-A.5.19-SUPPLIER-SECURITY"),
                    new[] { "supplier", "vendor", "third party", "third-party", "subprocessor" },
                    new[]
                    {
                        "Attach the supplier register and the security classification of each supplier.",
                        "Attach the security clauses or agreements with every supplier that touches the service.",
                        "Attach the record that each supplier is reviewed, with the date and the outcome."
                    })
            };
        }

        /// <summary>
        /// Finds a catalog definition.
        /// </summary>
        /// <param name="controlId">The control id.</param>
        /// <returns>The definition.</returns>
        /// <exception cref="InvalidOperationException">The catalog has no such control.</exception>
        private static FrameworkControlDefinition Definition(string controlId)
        {
            FrameworkControlDefinition? definition = Iso27001ControlCatalog.Find(controlId);
            if (definition == null)
            {
                throw new InvalidOperationException("The ISO 27001 catalog has no control " + controlId + ".");
            }

            return definition;
        }
    }
}
