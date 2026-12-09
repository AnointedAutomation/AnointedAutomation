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
                new HumanEvidenceCollector(
                    scan,
                    Definition("ISO27001-ISMS-SCOPE"),
                    new[] { "isms scope", "isms-scope", "scope statement", "scope of the isms" },
                    new[]
                    {
                        "Attach the approved ISMS scope statement, with its boundaries and the interfaces it depends on.",
                        "Attach the list of products, services, locations and technologies inside the scope.",
                        "Attach the record that the scope was reviewed after the last significant change."
                    }),
                new HumanEvidenceCollector(
                    scan,
                    Definition("ISO27001-RISK-ASSESSMENT"),
                    new[] { "risk assessment", "risk-assessment", "risk register", "risk treatment", "risk-treatment" },
                    new[]
                    {
                        "Attach the risk assessment method and the acceptance criteria.",
                        "Attach the current risk register, with an owner and a treatment for every risk.",
                        "Attach the record that the risks were reassessed on the planned schedule."
                    }),
                new HumanEvidenceCollector(
                    scan,
                    Definition("ISO27001-STATEMENT-OF-APPLICABILITY"),
                    new[] { "statement of applicability", "statement-of-applicability", "soa" },
                    new[]
                    {
                        "Review the generated Statement of Applicability draft and justify every control marked not applicable.",
                        "Attach the approved statement, with the name and date of the person who approved it.",
                        "Attach the record that the statement is reviewed when the risk assessment changes."
                    }),
                new HumanEvidenceCollector(
                    scan,
                    Definition("ISO27001-MANAGEMENT-REVIEW"),
                    new[] { "management review", "management-review", "isms review", "steering committee" },
                    new[]
                    {
                        "Attach the management review minutes and who attended.",
                        "Attach the inputs reviewed (audit results, incidents, risk status, objectives) and the decisions taken.",
                        "Attach the cadence of the review and the date of the next one."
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
                new IsoAssetInventoryCollector(scan, Definition("ISO27001-A.5.9-ASSET-INVENTORY")),
                new IsoClassificationCollector(scan, Definition("ISO27001-A.5.12-CLASSIFICATION")),
                new SharedAccessControlCollector(scan, Definition("ISO27001-A.5.15-ACCESS-CONTROL")),
                new SharedCredentialCollector(scan, Definition("ISO27001-A.5.17-AUTHENTICATION")),
                new HumanEvidenceCollector(
                    scan,
                    Definition("ISO27001-A.5.19-SUPPLIER-SECURITY"),
                    new[] { "supplier", "vendor", "third party", "third-party", "subprocessor" },
                    new[]
                    {
                        "Attach the supplier register and the security classification of each supplier.",
                        "Attach the security clauses or agreements with every supplier that touches the service.",
                        "Attach the record that each supplier is reviewed, with the date and the outcome."
                    }),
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
                new SharedDataInventoryCollector(scan, Definition("ISO27001-A.5.34-PRIVACY")),
                new HumanEvidenceCollector(
                    scan,
                    Definition("ISO27001-A.6.1-SCREENING"),
                    new[] { "screening", "background check", "background-check", "pre-employment" },
                    new[]
                    {
                        "Attach the screening policy and the legal or contractual basis for it.",
                        "Attach the background verification record for each person with access.",
                        "Attach the record that screening is repeated where the role requires it."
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
                    Definition("ISO27001-A.6.6-CONFIDENTIALITY-AGREEMENTS"),
                    new[] { "non-disclosure", "confidentiality agreement", "nda" },
                    new[]
                    {
                        "Attach the signed confidentiality or non-disclosure agreement for every person with access.",
                        "Attach the record that the agreement is reviewed when a role changes.",
                        "Attach the record that the obligation continues after the person leaves."
                    }),
                new HumanEvidenceCollector(
                    scan,
                    Definition("ISO27001-A.7.1-PHYSICAL-PERIMETERS"),
                    new[] { "physical security", "physical-security", "perimeter", "badge", "facility" },
                    new[]
                    {
                        "Attach the perimeter controls and the entry records for the period.",
                        "Attach the list of who may enter each area and the review of it.",
                        "Attach the record of the last physical security inspection."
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
                    Definition("ISO27001-A.7.10-STORAGE-MEDIA"),
                    new[] { "storage media", "storage-media", "media disposal", "wipe", "shred" },
                    new[]
                    {
                        "Attach the media handling procedure and where media is stored.",
                        "Attach the disposal record that shows retired media and equipment were wiped or destroyed.",
                        "Attach the encryption and custody record for removable media."
                    }),
                new IsoPrivilegedAccessCollector(scan, Definition("ISO27001-A.8.2-PRIVILEGED-ACCESS")),
                new IsoSecureAuthenticationCollector(scan, Definition("ISO27001-A.8.5-SECURE-AUTHENTICATION")),
                new SharedDependencyVulnerabilityCollector(scan, Definition("ISO27001-A.8.8-DEPENDENCY-VULNERABILITIES")),
                new IsoConfigurationManagementCollector(scan, Definition("ISO27001-A.8.9-CONFIGURATION-MANAGEMENT")),
                new SharedRetentionDeletionCollector(scan, Definition("ISO27001-A.8.10-INFORMATION-DELETION")),
                new IsoDataLeakagePreventionCollector(scan, Definition("ISO27001-A.8.12-DATA-LEAKAGE-PREVENTION")),
                new SharedBackupCollector(scan, Definition("ISO27001-A.8.13-BACKUP")),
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
                new SharedEncryptionAtRestCollector(scan, Definition("ISO27001-A.8.24-ENCRYPTION-AT-REST")),
                new SharedEncryptionInTransitCollector(scan, Definition("ISO27001-A.8.24-ENCRYPTION-IN-TRANSIT")),
                new IsoSecureDevelopmentCollector(scan, Definition("ISO27001-A.8.25-SECURE-DEVELOPMENT")),
                new IsoSecurityRequirementsCollector(scan, Definition("ISO27001-A.8.26-SECURITY-REQUIREMENTS")),
                new HumanEvidenceCollector(
                    scan,
                    Definition("ISO27001-A.8.27-SECURE-ARCHITECTURE"),
                    new[] { "architecture", "threat model", "threat-model", "design review", "security architecture" },
                    new[]
                    {
                        "Attach the secure architecture principles and the threat model for the service.",
                        "Attach the record that a design change is reviewed against them before it is built.",
                        "Attach the list of the trust boundaries and the data flows across them."
                    }),
                new IsoSecureCodingCollector(scan, Definition("ISO27001-A.8.28-SECURE-CODING")),
                new IsoSecurityTestingCollector(scan, Definition("ISO27001-A.8.29-SECURITY-TESTING")),
                new IsoPipelineAndReviewCollector(scan, Definition("ISO27001-A.8.32-CHANGE-MANAGEMENT"), "change")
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
