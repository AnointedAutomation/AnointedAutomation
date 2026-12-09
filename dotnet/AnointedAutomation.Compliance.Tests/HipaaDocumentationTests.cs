// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Keeps the HIPAA skill aligned with issue #714: the catalog must cover every Security Rule and Privacy Rule
    /// provision the issue names, the human evidence controls must stay human, and the skill must document the new
    /// checks and the fresh-chat test.
    /// </summary>
    public class HipaaDocumentationTests
    {
        /// <summary>
        /// Proves that the catalog maps every provision the issue names: PHI detection in schemas and logs, access
        /// control and unique user IDs, audit controls, integrity, person authentication, transmission security,
        /// encryption at rest, automatic logoff, minimum necessary and backup and disaster recovery.
        /// </summary>
        [Fact]
        public void Catalog_CoversEveryProvisionTheIssueNames()
        {
            string[] required =
            {
                "HIPAA-164.312(a)(1)-ACCESS-CONTROL", "HIPAA-164.312(a)(2)(i)-UNIQUE-USER-IDS",
                "HIPAA-164.312(a)(2)(iii)-AUTOMATIC-LOGOFF", "HIPAA-164.312(a)(2)(iv)-ENCRYPTION-AT-REST",
                "HIPAA-164.312(b)-AUDIT-CONTROLS", "HIPAA-164.312(b)-PHI-IN-LOGS", "HIPAA-164.312(c)(1)-INTEGRITY",
                "HIPAA-164.312(d)-PERSON-AUTHENTICATION", "HIPAA-164.312(e)(1)-ENCRYPTION-IN-TRANSIT",
                "HIPAA-PHI-SCHEMAS", "HIPAA-164.502(b)-MINIMUM-NECESSARY", "HIPAA-164.308(a)(7)-BACKUP",
                "HIPAA-164.308(a)(7)(ii)(D)-RESTORE-TEST"
            };

            foreach (string controlId in required)
            {
                FrameworkControlDefinition? definition = HipaaControlCatalog.Find(controlId);
                Assert.True(definition != null, "The HIPAA catalog has no control " + controlId + ".");
                Assert.False(string.IsNullOrWhiteSpace(definition!.Requirement));
                Assert.False(string.IsNullOrWhiteSpace(definition.Remediation));
            }
        }

        /// <summary>
        /// Proves that business associate agreements, risk analysis, workforce training, the contingency plan and
        /// physical safeguards stay human evidence, so a run can never claim a document as passed.
        /// </summary>
        [Fact]
        public void Catalog_KeepsTheDocumentControlsAsHumanEvidence()
        {
            string[] human =
            {
                "HIPAA-164.308(b)-BUSINESS-ASSOCIATE-AGREEMENTS", "HIPAA-164.308(a)(1)(ii)(A)-RISK-ANALYSIS",
                "HIPAA-164.308(a)(5)-TRAINING", "HIPAA-164.308(a)(7)(ii)(D)-RESTORE-TEST",
                "HIPAA-164.310-PHYSICAL-SAFEGUARDS"
            };

            foreach (string controlId in human)
            {
                FrameworkControlDefinition? definition = HipaaControlCatalog.Find(controlId);
                Assert.True(definition != null, "The HIPAA catalog has no control " + controlId + ".");
                Assert.True(definition!.NeedsHumanEvidence, controlId + " must need human evidence.");
            }
        }

        /// <summary>
        /// Proves that the skill documents the new checks, the restore test a person must supply, the readiness
        /// disclaimer and the fresh-chat test, so a new session can run it from the SKILL.md alone.
        /// </summary>
        [Fact]
        public void Skill_DocumentsTheNewChecksAndTheFreshChatTest()
        {
            string text = File.ReadAllText(Path.Combine(SkillDirectory(), "SKILL.md"));

            Assert.Contains("PHI-IN-LOGS", text);
            Assert.Contains("PHI-SCHEMAS", text);
            Assert.Contains("MINIMUM-NECESSARY", text);
            Assert.Contains("RESTORE-TEST", text);
            Assert.Contains("unique user ID", text);
            Assert.Contains("readiness check, not a certification", text);
            Assert.Contains("accredited", text);
            Assert.Contains("Fresh-chat test", text);
            Assert.Contains("Fixtures/frameworks/gaps", text);
            Assert.Contains("Fixtures/frameworks/clean", text);
        }

        /// <summary>
        /// Proves that the machine-readable catalog names the Security Rule and Privacy Rule sources the new controls
        /// cite, so a reader of the YAML sees the same provisions the auditor implements.
        /// </summary>
        [Fact]
        public void ControlsYaml_NamesTheSecurityAndPrivacyRuleSources()
        {
            string text = File.ReadAllText(Path.Combine(SkillDirectory(), "controls.yaml"));

            Assert.Contains("164.312(a)(2)(i)", text);
            Assert.Contains("164.312(c)(1)", text);
            Assert.Contains("164.312(d)", text);
            Assert.Contains("164.502(b)", text);
            Assert.Contains("164.514(b)", text);
        }

        /// <summary>
        /// The skill directory under the test output.
        /// </summary>
        /// <returns>The path.</returns>
        private static string SkillDirectory()
        {
            return Path.Combine(AppContext.BaseDirectory, "skills", "compliance", "hipaa");
        }
    }
}
