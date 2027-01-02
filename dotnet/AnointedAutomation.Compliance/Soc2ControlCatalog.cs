// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

using static AnointedAutomation.Compliance.FrameworkDefinitions;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// The SOC 2 Trust Services Criteria controls the auditor can report, shared by the code, <c>controls.yaml</c> and
    /// <c>SKILL.md</c>.
    /// </summary>
    public static class Soc2ControlCatalog
    {
        private const string ChangeManagementControl = "TSC CC8.1 change management";

        /// <summary>
        /// Every SOC 2 control in catalog order: the automated checks first, then the human evidence documents.
        /// </summary>
        public static IReadOnlyList<FrameworkControlDefinition> All { get; } = Build();

        /// <summary>
        /// Finds a control by its id.
        /// </summary>
        /// <param name="controlId">The id to look for.</param>
        /// <returns>The definition, or null when no control carries that id.</returns>
        public static FrameworkControlDefinition? Find(string controlId)
        {
            return ControlCatalogLookup.Find(All, controlId);
        }

        /// <summary>
        /// Builds the catalog.
        /// </summary>
        /// <returns>Every control definition.</returns>
        private static List<FrameworkControlDefinition> Build()
        {
            return new List<FrameworkControlDefinition>
            {
                Control("SOC2-CC6-ACCESS-CONTROL", "Logical access to systems and data is authenticated and authorized", "TSC CC6.1 and CC6.2 logical and physical access controls", "Authenticate every endpoint and authorize each action against a role or policy."),
                Control("SOC2-CC6-MFA", "Multi-factor authentication protects access to systems and data", "TSC CC6.1 logical access controls", "Add a second authentication factor (TOTP, WebAuthn or a push prompt) to sign-in and to privileged actions."),
                Control("SOC2-CC6-LEAST-PRIVILEGE", "Access is limited to the roles and permissions each person needs", "TSC CC6.3 role-based access and least privilege", "Guard every endpoint with a role, permission or policy check instead of authentication alone."),
                Control("SOC2-CC6-SECRETS", "Credentials are not hardcoded in source or configuration", "TSC CC6.1 protection of credentials", "Move every credential to a secret store or an environment variable and rotate the exposed value."),
                Control("SOC2-CC6-ENCRYPTION-AT-REST", "Data at rest is encrypted", "TSC CC6.7 transmission, movement and removal of information", "Encrypt every data store and bucket at rest and keep the key material outside the repository."),
                Control("SOC2-CC6-ENCRYPTION-IN-TRANSIT", "Data in transit is protected with TLS", "TSC CC6.7 transmission, movement and removal of information", "Require HTTPS for every endpoint and redirect or refuse plaintext connections."),
                Control("SOC2-CC7-AUDIT-LOGGING", "Security-relevant events are recorded in an audit log", "TSC CC7.2 and CC7.3 monitoring and evaluation of security events", "Write authentication, authorization and change events to an audit log with the actor and the time."),
                Control("SOC2-CC7-ERROR-LOGGING", "Caught exceptions are written to the log", "TSC CC7.2 monitoring of system events", "Log every caught exception with its stack trace and the operation that failed before handling, returning or rethrowing it."),
                Control("SOC2-CC7-ALERTING", "Security events raise an alert to a monitored route", "TSC CC7.2 and CC7.3 monitoring and detection of security events", "Route security and error alerts to a monitored channel with a named on-call owner."),
                Control("SOC2-CC7-INCIDENT-RESPONSE", "Security incidents are detected, triaged and responded to under a documented program", "TSC CC7.3 to CC7.5 incident response", "Document the incident response plan, the escalation path and the post-incident review, and attach them as evidence.", true),
                Control("SOC2-CC8-CI", "Automated tests and builds run on every change", ChangeManagementControl, "Add a CI pipeline that builds and tests every pull request, and block the merge when it fails."),
                Control("SOC2-CC8-CODE-REVIEW", "A second person reviews every change before it lands", ChangeManagementControl, "Require an approving review through CODEOWNERS or the repository host's review setting."),
                Control("SOC2-CC8-PROTECTED-BRANCHES", "The release branch is protected against unreviewed pushes", ChangeManagementControl, "Protect the release branch, require the CI check and a review, and restrict who may push."),
                Control("SOC2-CC8-CHANGE-MANAGEMENT", "Changes are authorized, tested and reviewed before release", ChangeManagementControl, "Record the change approval, the automated test evidence and the reviewer for each release.", true),
                Control("SOC2-CC9-VENDOR-INVENTORY", "Third-party dependencies and services are inventoried", "TSC CC9.1 vendor and business partner risk", "Keep a dependency manifest and lock file, and record every hosted service the product relies on."),
                Control("SOC2-CC9-VENDOR-CONTRACTS", "Vendor contracts and security assessments are current", "TSC CC9.1 and CC9.2 vendor risk management", "Attach the contract, the security assessment and the review date for each vendor that handles data.", true),
                Control("SOC2-A1-BACKUPS", "Data is backed up and restores are tested", "TSC A1.2 and A1.3 availability", "Configure scheduled backups and record a successful restore test."),
                Control("SOC2-A1-HEALTH-CHECKS", "The service reports its health so failures are detected quickly", "TSC A1.1 and A1.2 availability", "Expose a health or readiness endpoint and monitor it."),
                Control("SOC2-C1-DATA-INVENTORY", "Confidential data is inventoried with a purpose and a retention period", "TSC C1.1 and P4.1 confidentiality and privacy", "Add a data-inventory.yaml that names every personal or confidential field with its purpose and retention period."),
                Control("SOC2-C1-KEY-ROTATION", "Encryption keys and credentials are rotated", "TSC C1.1 and CC6.1 confidentiality and key management", "Rotate keys and credentials on a schedule through a key vault or secrets manager, and record the last rotation."),
                Control("SOC2-P4-RETENTION", "Confidential data is deleted when its retention period ends", "TSC P4.2 and P4.3 retention and disposal", "Add a scheduled job that deletes or anonymises data once its retention period ends."),
                Control("SOC2-CC7-DEPENDENCY-VULNERABILITIES", "Third-party dependencies are scanned for known vulnerabilities", "TSC CC7.1 detection of configuration and vulnerability issues", "Add a dependency scanner to CI and upgrade every package the local advisory data flags."),
                Control("SOC2-CC3-RISK-ASSESSMENT", "Risks are identified and assessed on a schedule", "TSC CC3.1 and CC3.2 risk assessment", "Attach the current risk assessment and the schedule on which it is reviewed.", true),
                Control("SOC2-CC1-POLICIES", "Security policies are documented, approved and communicated", "TSC CC1.1 to CC1.5 control environment", "Attach the approved security policies and the record that staff acknowledged them.", true),
                Control("SOC2-CC1-HR-ONBOARDING", "Access is granted and removed through HR onboarding and offboarding", "TSC CC1.4 and CC6.2 competence and access removal", "Attach the onboarding and offboarding checklist, the access grant for each hire and the revocation for each leaver.", true),
                Control("SOC2-CC1-BOARD-OVERSIGHT", "The board or an equivalent body oversees the security program", "TSC CC1.2 board oversight", "Attach the board or owner meeting minutes that record security oversight and the management review.", true),
                Control("SOC2-CC2-TRAINING", "Personnel are trained on their security responsibilities", "TSC CC1.4 and CC2.2 competence and training", "Attach the security awareness training record for the current period.", true)
            };
        }
    }
}
