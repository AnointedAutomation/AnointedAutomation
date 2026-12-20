// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// One control in a SOC 2, ISO/IEC 27001 or HIPAA readiness catalog: what it checks, the criterion it maps to and
    /// how to fix it.
    /// </summary>
    public sealed class FrameworkControlDefinition
    {
        /// <summary>
        /// The stable id of the control, which is also the rule id of its findings.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// True when the control always reports <see cref="ControlStatus.NeedsHumanEvidence"/>, because no code can
        /// prove a policy, a training record, a contract or physical security.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        public bool NeedsHumanEvidence { get; set; }

        /// <summary>
        /// What the owner must change when the control fails.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        public string Remediation { get; set; } = string.Empty;

        /// <summary>
        /// The framework criterion or clause the control maps to.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        public string Requirement { get; set; } = string.Empty;

        /// <summary>
        /// The human readable title of the control.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        public string Title { get; set; } = string.Empty;
    }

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

        /// <summary>
        /// Builds one control definition.
        /// </summary>
        /// <param name="id">The control id.</param>
        /// <param name="title">The title.</param>
        /// <param name="requirement">The criterion.</param>
        /// <param name="remediation">How to fix a failure.</param>
        /// <param name="needsHumanEvidence">Whether the control always needs a document or attestation.</param>
        /// <returns>The definition.</returns>
        private static FrameworkControlDefinition Control(string id, string title, string requirement, string remediation, bool needsHumanEvidence = false)
        {
            return new FrameworkControlDefinition
            {
                Id = id,
                Title = title,
                Requirement = requirement,
                Remediation = remediation,
                NeedsHumanEvidence = needsHumanEvidence
            };
        }
    }

    /// <summary>
    /// The ISO/IEC 27001:2022 Annex A controls the auditor can report, shared by the code, <c>controls.yaml</c> and
    /// <c>SKILL.md</c>.
    /// </summary>
    public static class Iso27001ControlCatalog
    {
        /// <summary>
        /// Every ISO 27001 control in catalog order: the automated checks first, then the human evidence documents.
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
                Control("ISO27001-ISMS-SCOPE", "The ISMS scope is defined and documented", "Clause 4.3 determining the scope of the ISMS", "Attach the ISMS scope statement, its boundaries and the interfaces on which it depends.", true),
                Control("ISO27001-RISK-ASSESSMENT", "Information security risks are assessed and treated on a schedule", "Clause 6.1.2 and 6.1.3 risk assessment and risk treatment", "Attach the risk assessment method, the risk register with owners, and the risk treatment plan.", true),
                Control("ISO27001-STATEMENT-OF-APPLICABILITY", "The Statement of Applicability is approved and current", "Clause 6.1.3 d) statement of applicability", "Review the generated Statement of Applicability draft, justify every exclusion, approve it and record who approved it.", true),
                Control("ISO27001-MANAGEMENT-REVIEW", "Top management reviews the ISMS at planned intervals", "Clause 9.3 management review", "Attach the management review minutes, their inputs and outputs, and the review cadence.", true),
                Control("ISO27001-A.5.1-POLICIES", "The information security policy is defined, approved and communicated", "Annex A 5.1 policies for information security", "Attach the approved information security policy and the record that staff acknowledged it.", true),
                Control("ISO27001-A.5.9-ASSET-INVENTORY", "Assets and data are inventoried and owned", "Annex A 5.9 inventory of information and other associated assets", "Add a data-inventory.yaml or an asset inventory, or keep a dependency manifest that lists what the service relies on."),
                Control("ISO27001-A.5.12-CLASSIFICATION", "Information is classified according to its sensitivity", "Annex A 5.12 classification of information", "Declare a classification on every data inventory entry, for example classification: confidential."),
                Control("ISO27001-A.5.15-ACCESS-CONTROL", "Access to information and systems follows the access control policy", "Annex A 5.15 access control", "Authenticate every endpoint and authorize each action against a role or policy."),
                Control("ISO27001-A.5.17-AUTHENTICATION", "Authentication information is protected from disclosure", "Annex A 5.17 authentication information", "Move every credential to a secret store or an environment variable and rotate the exposed value."),
                Control("ISO27001-A.5.19-SUPPLIER-SECURITY", "Supplier security is governed by agreements and monitoring", "Annex A 5.19 to 5.22 supplier relationships", "Attach the supplier security agreements and the record that each supplier is reviewed.", true),
                Control("ISO27001-A.5.24-INCIDENT-MANAGEMENT", "Information security incidents are managed through documented procedures", "Annex A 5.24 to 5.27 incident management", "Attach the incident management procedure, the escalation path and the post-incident review.", true),
                Control("ISO27001-A.5.34-PRIVACY", "Personal data is identified and its protection is planned", "Annex A 5.34 privacy and protection of personal identifiable information", "Add a data-inventory.yaml that names every personal data field with its purpose and retention period."),
                Control("ISO27001-A.6.1-SCREENING", "Personnel are screened before access is granted", "Annex A 6.1 screening", "Attach the background verification record for each person with access, and the screening policy.", true),
                Control("ISO27001-A.6.3-TRAINING", "Personnel receive security awareness and training", "Annex A 6.3 information security awareness, education and training", "Attach the security awareness training record for the current period.", true),
                Control("ISO27001-A.6.6-CONFIDENTIALITY-AGREEMENTS", "Personnel sign confidentiality agreements", "Annex A 6.6 confidentiality or non-disclosure agreements", "Attach the signed confidentiality agreement for every person with access, and the review of it.", true),
                Control("ISO27001-A.7.1-PHYSICAL-PERIMETERS", "Physical security perimeters protect information processing facilities", "Annex A 7.1 physical security perimeters", "Attach the perimeter controls, the entry records and the review of who may enter.", true),
                Control("ISO27001-A.7.4-PHYSICAL-SECURITY", "Physical security perimeters protect facilities and equipment", "Annex A 7.4 physical security monitoring", "Attach the physical security controls, the access records and the monitoring evidence.", true),
                Control("ISO27001-A.7.10-STORAGE-MEDIA", "Storage media are managed and securely disposed of", "Annex A 7.10 to 7.14 storage media and equipment", "Attach the media handling and disposal procedure, and the record that retired media and equipment were wiped.", true),
                Control("ISO27001-A.8.2-PRIVILEGED-ACCESS", "Privileged access rights are restricted and reviewed", "Annex A 8.2 privileged access rights", "Guard every administrative route with a role or policy check and review who holds the privileged role."),
                Control("ISO27001-A.8.5-SECURE-AUTHENTICATION", "Secure authentication protects access to systems", "Annex A 8.5 secure authentication", "Use a key derivation function for stored credentials and a strong factor (PKCE, MFA, TOTP or WebAuthn) at sign-in."),
                Control("ISO27001-A.8.8-DEPENDENCY-VULNERABILITIES", "Technical vulnerabilities in dependencies are identified and managed", "Annex A 8.8 management of technical vulnerabilities", "Add a dependency scanner to CI and upgrade every package the local advisory data flags."),
                Control("ISO27001-A.8.9-CONFIGURATION-MANAGEMENT", "Configurations are baselined and hardened", "Annex A 8.9 configuration management", "Keep a configuration baseline in the checkout and remove insecure defaults such as debug mode and any-origin CORS."),
                Control("ISO27001-A.8.10-INFORMATION-DELETION", "Information is deleted when it is no longer required", "Annex A 8.10 information deletion", "Add a scheduled job that deletes or anonymises data once its retention period ends."),
                Control("ISO27001-A.8.12-DATA-LEAKAGE-PREVENTION", "Data leakage is prevented and personal data stays out of logs", "Annex A 8.12 data leakage prevention", "Stop passing credentials, secrets or personal identifiers to a log or print call, and redact them at the boundary."),
                Control("ISO27001-A.8.13-BACKUP", "Backups are maintained and tested", "Annex A 8.13 information backup", "Configure scheduled backups and record a successful restore test."),
                Control("ISO27001-A.8.15-LOGGING", "Event logs record activities, exceptions and security events", "Annex A 8.15 logging", "Write authentication, authorization and change events to an audit log with the actor and the time."),
                Control("ISO27001-A.8.16-MONITORING", "Systems are monitored and monitored activity is reviewed", "Annex A 8.16 monitoring activities", "Attach the monitoring and alerting configuration, the alert route and the review record.", true),
                Control("ISO27001-A.8.24-ENCRYPTION-AT-REST", "Cryptography protects data at rest", "Annex A 8.24 use of cryptography", "Encrypt every data store and bucket at rest and keep the key material outside the repository."),
                Control("ISO27001-A.8.24-ENCRYPTION-IN-TRANSIT", "Cryptography protects data in transit", "Annex A 8.24 use of cryptography", "Require HTTPS for every endpoint and redirect or refuse plaintext connections."),
                Control("ISO27001-A.8.25-SECURE-DEVELOPMENT", "Secure development is governed by a documented, automated process", "Annex A 8.25 secure development life cycle", "Run a CI pipeline on every change and require a second person's review before it lands."),
                Control("ISO27001-A.8.26-SECURITY-REQUIREMENTS", "Security requirements and input validation are applied to applications", "Annex A 8.26 application security requirements", "Validate and sanitise every input the application accepts, against an explicit requirement."),
                Control("ISO27001-A.8.27-SECURE-ARCHITECTURE", "Secure architecture principles are defined and applied", "Annex A 8.27 secure system architecture and engineering principles", "Attach the architecture principles, the threat model and the record that changes are reviewed against them.", true),
                Control("ISO27001-A.8.28-SECURE-CODING", "Secure coding practices prevent injection and unsafe evaluation", "Annex A 8.28 secure coding", "Replace dynamic evaluation and string-built queries with reviewed, parameterised calls."),
                Control("ISO27001-A.8.29-SECURITY-TESTING", "Security testing runs in the development and release process", "Annex A 8.29 security testing in development and acceptance", "Add a security scanner (CodeQL, Semgrep, Snyk, Dependabot or an equivalent) to the pipeline."),
                Control("ISO27001-A.8.32-CHANGE-MANAGEMENT", "Changes are tested and reviewed before they are released", "Annex A 8.32 change management", "Test every change in CI and require a review through CODEOWNERS or the repository host's review setting.")
            };
        }

        /// <summary>
        /// Builds one control definition.
        /// </summary>
        /// <param name="id">The control id.</param>
        /// <param name="title">The title.</param>
        /// <param name="requirement">The clause.</param>
        /// <param name="remediation">How to fix a failure.</param>
        /// <param name="needsHumanEvidence">Whether the control always needs a document or attestation.</param>
        /// <returns>The definition.</returns>
        private static FrameworkControlDefinition Control(string id, string title, string requirement, string remediation, bool needsHumanEvidence = false)
        {
            return new FrameworkControlDefinition
            {
                Id = id,
                Title = title,
                Requirement = requirement,
                Remediation = remediation,
                NeedsHumanEvidence = needsHumanEvidence
            };
        }
    }

    /// <summary>
    /// The HIPAA Security and Privacy Rule controls the auditor can report, shared by the code, <c>controls.yaml</c>
    /// and <c>SKILL.md</c>.
    /// </summary>
    public static class HipaaControlCatalog
    {
        /// <summary>
        /// Every HIPAA control in catalog order: the automated checks first, then the human evidence documents.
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
                Control("HIPAA-164.312(a)(1)-ACCESS-CONTROL", "Electronic PHI access is limited to authorized users", "45 CFR 164.312(a)(1) access control", "Authenticate every endpoint that reaches PHI and authorize each action against a role or policy."),
                Control("HIPAA-164.312(a)(2)(iv)-ENCRYPTION-AT-REST", "Electronic PHI at rest is encrypted", "45 CFR 164.312(a)(2)(iv) encryption and decryption (addressable)", "Encrypt every data store and bucket that holds PHI at rest and keep the key material outside the repository."),
                Control("HIPAA-164.312(e)(1)-ENCRYPTION-IN-TRANSIT", "Electronic PHI in transit is protected with encryption", "45 CFR 164.312(e)(1) and (e)(2)(ii) transmission security", "Require HTTPS for every endpoint and redirect or refuse plaintext connections."),
                Control("HIPAA-164.312(b)-AUDIT-CONTROLS", "Audit controls record access to electronic PHI", "45 CFR 164.312(b) audit controls", "Write PHI access and change events to an audit log with the actor and the time."),
                Control("HIPAA-164.308(a)(7)-BACKUP", "Data backup, disaster recovery and emergency mode plans exist", "45 CFR 164.308(a)(7) contingency plan", "Configure scheduled backups and record a successful restore test."),
                Control("HIPAA-164.308(a)(1)(ii)(A)-RISK-ANALYSIS", "A risk analysis of PHI risks is performed and maintained", "45 CFR 164.308(a)(1)(ii)(A) risk analysis", "Attach the current risk analysis and the schedule on which it is reviewed.", true),
                Control("HIPAA-164.308(a)(6)-INCIDENT-PROCEDURES", "Security incident procedures are documented and followed", "45 CFR 164.308(a)(6) security incident procedures", "Attach the incident response procedure, the breach notification path and the post-incident review.", true),
                Control("HIPAA-164.308(a)(5)-TRAINING", "Workforce security awareness and training is provided", "45 CFR 164.308(a)(5) security awareness and training", "Attach the security awareness training record for the current period.", true),
                Control("HIPAA-164.310-PHYSICAL-SAFEGUARDS", "Physical safeguards protect PHI systems and media", "45 CFR 164.310 physical safeguards", "Attach the facility access controls, the workstation policy and the device and media records.", true),
                Control("HIPAA-164.316-POLICIES", "Security policies and procedures are documented and retained", "45 CFR 164.316 policies and documentation", "Attach the security policies, their approval record and the retention period.", true),
                Control("HIPAA-164.530(b)-PRIVACY-NOTICE", "A Notice of Privacy Practices is published and provided", "45 CFR 164.520 notice of privacy practices", "Attach the current Notice of Privacy Practices and the record that it is provided to patients.", true),
                Control("HIPAA-164.528-ACCOUNTING-OF-DISCLOSURES", "Disclosures of PHI are tracked for accounting", "45 CFR 164.528 accounting of disclosures", "Attach the disclosure log, or the record that no disclosures requiring an accounting occurred.", true),
                Control("HIPAA-164.308(b)-BUSINESS-ASSOCIATE-AGREEMENTS", "Business associate agreements cover every PHI processor", "45 CFR 164.308(b) and 164.314(a) business associate contracts", "Attach a signed business associate agreement for every processor that touches PHI.", true),
                Control("HIPAA-PHI-DATA-INVENTORY", "PHI is inventoried with a purpose and a retention period", "45 CFR 164.308(a)(1)(ii)(A) and 164.316 risk analysis and documentation", "Add a data-inventory.yaml that names every PHI field with its purpose and retention period."),
                Control("HIPAA-164.530(j)-RETENTION", "PHI and compliance documentation are retained and deleted on schedule", "45 CFR 164.530(j) and 164.316(b)(2) retention", "Add a scheduled job that deletes or anonymises PHI once its retention period ends."),
                Control("HIPAA-164.308(a)(5)(ii)(B)-MALWARE-PROTECTION", "Protection from malicious software includes dependency vulnerability scanning", "45 CFR 164.308(a)(5)(ii)(B) protection from malicious software", "Add a dependency scanner to CI and upgrade every package the local advisory data flags."),
                Control("HIPAA-164.312(a)(2)(i)-UNIQUE-USER-IDS", "Every user is identified by a unique user ID", "45 CFR 164.312(a)(2)(i) unique user identification", "Remove shared and default accounts and give every person their own account."),
                Control("HIPAA-164.312(d)-PERSON-AUTHENTICATION", "The person or entity seeking access is authenticated", "45 CFR 164.312(d) person or entity authentication", "Verify a credential, a key or a second factor for every person or service that reaches electronic PHI."),
                Control("HIPAA-164.312(c)(1)-INTEGRITY", "Electronic PHI is protected against improper alteration or destruction", "45 CFR 164.312(c)(1) integrity", "Hash, sign or checksum stored PHI and verify it before use, so a changed record is detected."),
                Control("HIPAA-164.312(a)(2)(iii)-AUTOMATIC-LOGOFF", "Sessions end automatically after inactivity", "45 CFR 164.312(a)(2)(iii) automatic logoff", "Set an idle timeout and an absolute session or token lifetime, and end the session when either is reached."),
                Control("HIPAA-164.312(b)-PHI-IN-LOGS", "Logs do not carry electronic PHI", "45 CFR 164.312(b) audit controls and 164.502(b) minimum necessary", "Log the record identifier, the actor and the time, never a PHI field."),
                Control("HIPAA-PHI-SCHEMAS", "PHI fields in schemas and models are identified and protected", "45 CFR 164.312(a)(1) access control and 164.514(b) de-identification", "Mark every PHI field in a schema or model as sensitive and protect it with encryption, masking or log exclusion."),
                Control("HIPAA-164.502(b)-MINIMUM-NECESSARY", "Queries read only the PHI a task needs", "45 CFR 164.502(b) and 164.514(d) minimum necessary", "Select the columns the task needs instead of every column of a PHI table."),
                Control("HIPAA-164.308(a)(7)(ii)(D)-RESTORE-TEST", "Backups are restored and tested", "45 CFR 164.308(a)(7)(ii)(D) testing and revision procedures", "Attach the restore test record and the disaster recovery plan.", true)
            };
        }

        /// <summary>
        /// Builds one control definition.
        /// </summary>
        /// <param name="id">The control id.</param>
        /// <param name="title">The title.</param>
        /// <param name="requirement">The rule.</param>
        /// <param name="remediation">How to fix a failure.</param>
        /// <param name="needsHumanEvidence">Whether the control always needs a document or attestation.</param>
        /// <returns>The definition.</returns>
        private static FrameworkControlDefinition Control(string id, string title, string requirement, string remediation, bool needsHumanEvidence = false)
        {
            return new FrameworkControlDefinition
            {
                Id = id,
                Title = title,
                Requirement = requirement,
                Remediation = remediation,
                NeedsHumanEvidence = needsHumanEvidence
            };
        }
    }

    /// <summary>
    /// Looks a control up in a catalog by id.
    /// </summary>
    internal static class ControlCatalogLookup
    {
        /// <summary>
        /// Finds a control by its id.
        /// </summary>
        /// <param name="catalog">The catalog to search.</param>
        /// <param name="controlId">The id to look for.</param>
        /// <returns>The definition, or null when no control carries that id.</returns>
        public static FrameworkControlDefinition? Find(IReadOnlyList<FrameworkControlDefinition> catalog, string controlId)
        {
            foreach (FrameworkControlDefinition definition in catalog)
            {
                if (string.Equals(definition.Id, controlId, StringComparison.Ordinal))
                {
                    return definition;
                }
            }

            return null;
        }
    }
}
