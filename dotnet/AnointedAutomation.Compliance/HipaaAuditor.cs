// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// Runs the HIPAA Security and Privacy Rule readiness audit over one checkout. It reads the checkout's code and
    /// configuration only: passing is a readiness signal, not a certification, and the documents code cannot prove stay
    /// human evidence.
    /// </summary>
    public static class HipaaAuditor
    {
        /// <summary>
        /// Audits a checkout against the HIPAA controls in <see cref="HipaaControlCatalog"/>.
        /// </summary>
        /// <param name="context">The checkout to inspect.</param>
        /// <param name="toolVersion">The version of the tool producing the run.</param>
        /// <returns>
        /// One validated <see cref="ComplianceRun"/> with the <see cref="ComplianceFramework.Hipaa"/> framework and one
        /// <see cref="ControlResult"/> per control in <see cref="HipaaControlCatalog"/>.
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
                throw new ArgumentOutOfRangeException(nameof(toolVersion), "A HIPAA audit needs a tool version.");
            }

            SharedEvidenceScan scan = SharedEvidenceScan.Load(context);
            return FrameworkAudit.Run(
                ComplianceFramework.Hipaa,
                "hipaa",
                HipaaControlCatalog.All,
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
                new SharedAccessControlCollector(scan, Definition("HIPAA-164.312(a)(1)-ACCESS-CONTROL")),
                new SharedEncryptionAtRestCollector(scan, Definition("HIPAA-164.312(a)(2)(iv)-ENCRYPTION-AT-REST")),
                new SharedEncryptionInTransitCollector(scan, Definition("HIPAA-164.312(e)(1)-ENCRYPTION-IN-TRANSIT")),
                new SharedAuditLoggingCollector(scan, Definition("HIPAA-164.312(b)-AUDIT-CONTROLS")),
                new SharedBackupCollector(scan, Definition("HIPAA-164.308(a)(7)-BACKUP")),
                new HumanEvidenceCollector(
                    scan,
                    Definition("HIPAA-164.308(a)(1)(ii)(A)-RISK-ANALYSIS"),
                    new[] { "risk analysis", "risk-analysis", "risk assessment", "risk register" },
                    new[]
                    {
                        "Attach the current risk analysis, covering every system that creates, receives or transmits PHI.",
                        "Attach the risk register with likelihood, impact, owner and treatment.",
                        "Attach the schedule and the record of the last review."
                    }),
                new HumanEvidenceCollector(
                    scan,
                    Definition("HIPAA-164.308(a)(6)-INCIDENT-PROCEDURES"),
                    new[] { "incident response", "incident-response", "breach notification", "runbook", "security incident" },
                    new[]
                    {
                        "Attach the security incident procedure, including the breach notification path.",
                        "Attach the incident log for the period, or the record that no incident occurred.",
                        "Attach the post-incident review and the corrective actions it produced."
                    }),
                new HumanEvidenceCollector(
                    scan,
                    Definition("HIPAA-164.308(a)(5)-TRAINING"),
                    new[] { "security awareness", "security-awareness", "training" },
                    new[]
                    {
                        "Attach the workforce security awareness and training content and the completion record.",
                        "Attach the onboarding training record for new workforce members.",
                        "Attach the record of the last training refresh."
                    }),
                new HumanEvidenceCollector(
                    scan,
                    Definition("HIPAA-164.310-PHYSICAL-SAFEGUARDS"),
                    new[] { "physical security", "physical-security", "facility", "badge", "workstation" },
                    new[]
                    {
                        "Attach the facility access controls and the access records for the period.",
                        "Attach the workstation use and security policy, and the device and media controls.",
                        "Attach the disposal and re-use records for devices and media that held PHI."
                    }),
                new HumanEvidenceCollector(
                    scan,
                    Definition("HIPAA-164.316-POLICIES"),
                    new[] { "security policy", "security-policy", "hipaa", "privacy policy" },
                    new[]
                    {
                        "Attach the security policies and procedures and the approval record.",
                        "Attach the retention period for each policy and its documentation.",
                        "Attach the record of the last review and the changes it produced."
                    }),
                new HumanEvidenceCollector(
                    scan,
                    Definition("HIPAA-164.530(b)-PRIVACY-NOTICE"),
                    new[] { "notice of privacy practices", "privacy notice", "privacy-policy", "privacy policy" },
                    new[]
                    {
                        "Attach the current Notice of Privacy Practices and the date it took effect.",
                        "Attach the record that the notice is provided to patients and published.",
                        "Attach the record that the notice was reviewed after the last material change."
                    }),
                new HumanEvidenceCollector(
                    scan,
                    Definition("HIPAA-164.528-ACCOUNTING-OF-DISCLOSURES"),
                    new[] { "accounting of disclosures", "disclosure log", "disclosure-log" },
                    new[]
                    {
                        "Attach the disclosure log for the period, or the record that no disclosure requiring an accounting occurred.",
                        "Confirm each entry names the recipient, the date, the purpose and the PHI disclosed.",
                        "Confirm the process that answers a patient's accounting request within 30 days."
                    }),
                new HumanEvidenceCollector(
                    scan,
                    Definition("HIPAA-164.308(b)-BUSINESS-ASSOCIATE-AGREEMENTS"),
                    new[] { "business associate", "business-associate", "baa", "subprocessor" },
                    new[]
                    {
                        "Attach a signed business associate agreement for every processor that creates, receives, maintains or transmits PHI.",
                        "Confirm the agreements cover the breach notification duty and the subcontractor obligations.",
                        "Attach the supplier register that lists every processor and the date its agreement was last reviewed."
                    }),
                new SharedDataInventoryCollector(scan, Definition("HIPAA-PHI-DATA-INVENTORY")),
                new SharedRetentionDeletionCollector(scan, Definition("HIPAA-164.530(j)-RETENTION")),
                new SharedDependencyVulnerabilityCollector(scan, Definition("HIPAA-164.308(a)(5)(ii)(B)-MALWARE-PROTECTION")),
                new HipaaUniqueUserIdCollector(scan, Definition("HIPAA-164.312(a)(2)(i)-UNIQUE-USER-IDS")),
                new HipaaPersonAuthenticationCollector(scan, Definition("HIPAA-164.312(d)-PERSON-AUTHENTICATION")),
                new HipaaIntegrityCollector(scan, Definition("HIPAA-164.312(c)(1)-INTEGRITY")),
                new HipaaSessionLogoffCollector(scan, Definition("HIPAA-164.312(a)(2)(iii)-AUTOMATIC-LOGOFF")),
                new HipaaPhiInLogsCollector(scan, Definition("HIPAA-164.312(b)-PHI-IN-LOGS")),
                new HipaaPhiSchemaCollector(scan, Definition("HIPAA-PHI-SCHEMAS")),
                new HipaaMinimumNecessaryCollector(scan, Definition("HIPAA-164.502(b)-MINIMUM-NECESSARY")),
                new HumanEvidenceCollector(
                    scan,
                    Definition("HIPAA-164.308(a)(7)(ii)(D)-RESTORE-TEST"),
                    new[] { "restore test", "restore-test", "restore drill", "backup restore", "disaster recovery", "recovery test" },
                    new[]
                    {
                        "Attach the record of the last backup restore test, with the date and the outcome.",
                        "Attach the disaster recovery plan and the emergency mode operations procedure.",
                        "Attach the schedule on which the restore is tested and the review that follows."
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
            FrameworkControlDefinition? definition = HipaaControlCatalog.Find(controlId);
            if (definition == null)
            {
                throw new InvalidOperationException("The HIPAA catalog has no control " + controlId + ".");
            }

            return definition;
        }
    }
}
