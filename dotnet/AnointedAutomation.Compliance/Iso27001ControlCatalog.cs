// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

using static AnointedAutomation.Compliance.FrameworkDefinitions;

namespace AnointedAutomation.Compliance
{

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
    }
}
