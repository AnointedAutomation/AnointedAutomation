// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

using static AnointedAutomation.Compliance.FrameworkDefinitions;

namespace AnointedAutomation.Compliance
{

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
    }
}
