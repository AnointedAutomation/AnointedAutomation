// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// Runs the SOC 2 readiness audit over one checkout. It reads the checkout's code and configuration only: passing is
    /// a readiness signal, not a certification, and the documents code cannot prove stay human evidence.
    /// </summary>
    public static class Soc2Auditor
    {
        /// <summary>
        /// Audits a checkout against the SOC 2 Trust Services Criteria controls in <see cref="Soc2ControlCatalog"/>.
        /// </summary>
        /// <param name="context">The checkout to inspect.</param>
        /// <param name="toolVersion">The version of the tool producing the run.</param>
        /// <returns>
        /// One validated <see cref="ComplianceRun"/> with the <see cref="ComplianceFramework.Soc2"/> framework and one
        /// <see cref="ControlResult"/> per control in <see cref="Soc2ControlCatalog"/>.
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
                throw new ArgumentOutOfRangeException(nameof(toolVersion), "A SOC 2 audit needs a tool version.");
            }

            SharedEvidenceScan scan = SharedEvidenceScan.Load(context);
            return FrameworkAudit.Run(
                ComplianceFramework.Soc2,
                "soc2",
                Soc2ControlCatalog.All,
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
                new SharedAccessControlCollector(scan, Definition("SOC2-CC6-ACCESS-CONTROL")),
                new Soc2MfaCollector(scan, Definition("SOC2-CC6-MFA")),
                new Soc2LeastPrivilegeCollector(scan, Definition("SOC2-CC6-LEAST-PRIVILEGE")),
                new SharedCredentialCollector(scan, Definition("SOC2-CC6-SECRETS")),
                new SharedEncryptionAtRestCollector(scan, Definition("SOC2-CC6-ENCRYPTION-AT-REST")),
                new SharedEncryptionInTransitCollector(scan, Definition("SOC2-CC6-ENCRYPTION-IN-TRANSIT")),
                new SharedAuditLoggingCollector(scan, Definition("SOC2-CC7-AUDIT-LOGGING")),
                new Soc2ExceptionLoggingCollector(scan, Definition("SOC2-CC7-ERROR-LOGGING")),
                new Soc2AlertingCollector(scan, Definition("SOC2-CC7-ALERTING")),
                new HumanEvidenceCollector(
                    scan,
                    Definition("SOC2-CC7-INCIDENT-RESPONSE"),
                    new[] { "incident response", "incident-response", "runbook", "postmortem", "security incident" },
                    new[]
                    {
                        "Attach the incident response plan, with severity levels and the escalation path.",
                        "Attach the incident log for the period, or the record that no incident occurred.",
                        "Attach the most recent post-incident review and the actions it produced."
                    }),
                new Soc2ContinuousIntegrationCollector(scan, Definition("SOC2-CC8-CI")),
                new Soc2CodeReviewCollector(scan, Definition("SOC2-CC8-CODE-REVIEW")),
                new Soc2ProtectedBranchCollector(scan, Definition("SOC2-CC8-PROTECTED-BRANCHES")),
                new HumanEvidenceCollector(
                    scan,
                    Definition("SOC2-CC8-CHANGE-MANAGEMENT"),
                    new[] { ".github/workflows", "pull_request", "codeowners", "CODEOWNERS" },
                    new[]
                    {
                        "Attach the change management procedure and the approval record for a sample of changes.",
                        "Attach the evidence that automated tests run before release and that a second person reviews the change.",
                        "Attach the release record for the period, naming who approved each release."
                    }),
                new Soc2VendorInventoryCollector(scan, Definition("SOC2-CC9-VENDOR-INVENTORY")),
                new SharedDependencyVulnerabilityCollector(scan, Definition("SOC2-CC7-DEPENDENCY-VULNERABILITIES")),
                new HumanEvidenceCollector(
                    scan,
                    Definition("SOC2-CC9-VENDOR-CONTRACTS"),
                    new[] { "vendor", "supplier", "contract", "data processing agreement", "security assessment" },
                    new[]
                    {
                        "Attach a current contract or data processing agreement for every vendor that handles data.",
                        "Attach the security or privacy assessment for each vendor and its review date.",
                        "Attach the record that each vendor was reviewed on its schedule and who approved it."
                    }),
                new SharedBackupCollector(scan, Definition("SOC2-A1-BACKUPS")),
                new Soc2HealthCheckCollector(scan, Definition("SOC2-A1-HEALTH-CHECKS")),
                new SharedDataInventoryCollector(scan, Definition("SOC2-C1-DATA-INVENTORY")),
                new Soc2KeyRotationCollector(scan, Definition("SOC2-C1-KEY-ROTATION")),
                new SharedRetentionDeletionCollector(scan, Definition("SOC2-P4-RETENTION")),
                new HumanEvidenceCollector(
                    scan,
                    Definition("SOC2-CC3-RISK-ASSESSMENT"),
                    new[] { "risk assessment", "risk-assessment", "risk register", "threat model" },
                    new[]
                    {
                        "Attach the current risk assessment, signed and dated.",
                        "Attach the risk register with owners, likelihood, impact and treatment.",
                        "Attach the schedule and the record of the last review."
                    }),
                new HumanEvidenceCollector(
                    scan,
                    Definition("SOC2-CC1-POLICIES"),
                    new[] { "security policy", "security-policy", "acceptable use", "code of conduct" },
                    new[]
                    {
                        "Attach the approved information security policy and the approval record.",
                        "Attach the record that staff acknowledged the policy.",
                        "Attach the schedule and the record of the last policy review."
                    }),
                new HumanEvidenceCollector(
                    scan,
                    Definition("SOC2-CC1-HR-ONBOARDING"),
                    new[] { "onboarding", "offboarding", "background check", "access revocation", "access removal" },
                    new[]
                    {
                        "Attach the onboarding checklist for each hire, naming the access granted and who approved it.",
                        "Attach the offboarding checklist for each leaver, naming the access removed and when.",
                        "Attach the background check record and the review that applies to each role."
                    }),
                new HumanEvidenceCollector(
                    scan,
                    Definition("SOC2-CC1-BOARD-OVERSIGHT"),
                    new[] { "board", "board minutes", "oversight", "governance", "management review" },
                    new[]
                    {
                        "Attach the board or owner meeting minutes that record security oversight.",
                        "Attach the charter or governance document that gives the board its oversight role.",
                        "Attach the management review record for the period."
                    }),
                new HumanEvidenceCollector(
                    scan,
                    Definition("SOC2-CC2-TRAINING"),
                    new[] { "security awareness", "security-awareness", "training" },
                    new[]
                    {
                        "Attach the security awareness training content and the completion record for the period.",
                        "Attach the onboarding training record for new staff.",
                        "Attach the phishing simulation or equivalent exercise results, if one runs."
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
            FrameworkControlDefinition? definition = Soc2ControlCatalog.Find(controlId);
            if (definition == null)
            {
                throw new InvalidOperationException("The SOC 2 catalog has no control " + controlId + ".");
            }

            return definition;
        }
    }
}
