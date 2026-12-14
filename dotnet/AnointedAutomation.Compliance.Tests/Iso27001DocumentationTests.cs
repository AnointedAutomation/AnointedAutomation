// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Keeps the ISO/IEC 27001 skill aligned with issue #713: the catalog must cover every Annex A control that leaves
    /// code or configuration evidence, the human evidence groups must stay human, and the skill must document the
    /// Statement of Applicability draft and the fresh-chat test.
    /// </summary>
    public class Iso27001DocumentationTests
    {
        /// <summary>
        /// Proves that the catalog maps every control the issue names, so a reader of the skill and a user of the auditor
        /// see the same Annex A coverage: organisational inventory and classification, privileged access, secure
        /// authentication, configuration management, data leakage prevention, logging, monitoring, cryptography, the
        /// secure development and testing controls, change management and the ISMS clauses.
        /// </summary>
        [Fact]
        public void Catalog_CoversEveryControlTheIssueNames()
        {
            string[] required =
            {
                "ISO27001-ISMS-SCOPE", "ISO27001-RISK-ASSESSMENT", "ISO27001-STATEMENT-OF-APPLICABILITY",
                "ISO27001-MANAGEMENT-REVIEW", "ISO27001-A.5.9-ASSET-INVENTORY", "ISO27001-A.5.12-CLASSIFICATION",
                "ISO27001-A.5.15-ACCESS-CONTROL", "ISO27001-A.5.17-AUTHENTICATION", "ISO27001-A.8.2-PRIVILEGED-ACCESS",
                "ISO27001-A.8.5-SECURE-AUTHENTICATION", "ISO27001-A.8.9-CONFIGURATION-MANAGEMENT",
                "ISO27001-A.8.12-DATA-LEAKAGE-PREVENTION", "ISO27001-A.8.15-LOGGING", "ISO27001-A.8.16-MONITORING",
                "ISO27001-A.8.24-ENCRYPTION-AT-REST", "ISO27001-A.8.24-ENCRYPTION-IN-TRANSIT",
                "ISO27001-A.8.25-SECURE-DEVELOPMENT", "ISO27001-A.8.26-SECURITY-REQUIREMENTS",
                "ISO27001-A.8.27-SECURE-ARCHITECTURE", "ISO27001-A.8.28-SECURE-CODING",
                "ISO27001-A.8.29-SECURITY-TESTING", "ISO27001-A.8.32-CHANGE-MANAGEMENT"
            };

            foreach (string controlId in required)
            {
                FrameworkControlDefinition? definition = Iso27001ControlCatalog.Find(controlId);
                Assert.True(definition != null, "The ISO/IEC 27001 catalog has no control " + controlId + ".");
                Assert.False(string.IsNullOrWhiteSpace(definition!.Requirement));
                Assert.False(string.IsNullOrWhiteSpace(definition.Remediation));
            }
        }

        /// <summary>
        /// Proves that the controls no code can prove stay human evidence: the ISMS scope, risk assessment, management
        /// review, the people controls and the physical controls, so a run can never claim them as passed.
        /// </summary>
        [Fact]
        public void Catalog_KeepsTheDocumentAndPeopleControlsAsHumanEvidence()
        {
            string[] human =
            {
                "ISO27001-ISMS-SCOPE", "ISO27001-RISK-ASSESSMENT", "ISO27001-STATEMENT-OF-APPLICABILITY",
                "ISO27001-MANAGEMENT-REVIEW", "ISO27001-A.6.1-SCREENING", "ISO27001-A.6.3-TRAINING",
                "ISO27001-A.6.6-CONFIDENTIALITY-AGREEMENTS", "ISO27001-A.7.1-PHYSICAL-PERIMETERS",
                "ISO27001-A.7.4-PHYSICAL-SECURITY", "ISO27001-A.7.10-STORAGE-MEDIA"
            };

            foreach (string controlId in human)
            {
                FrameworkControlDefinition? definition = Iso27001ControlCatalog.Find(controlId);
                Assert.True(definition != null, "The ISO/IEC 27001 catalog has no control " + controlId + ".");
                Assert.True(definition!.NeedsHumanEvidence, controlId + " must need human evidence.");
            }
        }

        /// <summary>
        /// Proves that the skill documents the Statement of Applicability draft, how to generate it, the review a person
        /// must perform and the fresh-chat test, so a new session can run the skill from the SKILL.md alone.
        /// </summary>
        [Fact]
        public void Skill_DocumentsTheStatementOfApplicabilityAndTheFreshChatTest()
        {
            string text = File.ReadAllText(Path.Combine(SkillDirectory(), "SKILL.md"));

            Assert.Contains("Statement of Applicability", text);
            Assert.Contains("StatementOfApplicabilityDraft.FromRun", text);
            Assert.Contains("--soa", text);
            Assert.Contains("not a certification", text);
            Assert.Contains("Fresh-chat test", text);
            Assert.Contains("Fixtures/frameworks/gaps", text);
            Assert.Contains("Fixtures/frameworks/clean", text);
            Assert.Contains("A.5 organisational", text);
            Assert.Contains("A.6 people", text);
            Assert.Contains("A.7 physical", text);
            Assert.Contains("A.8 technological", text);
        }

        /// <summary>
        /// Proves that the machine-readable catalog names the ISMS clauses and the Annex A groups the skill checks, so the
        /// YAML a fresh chat reads matches what the auditor implements.
        /// </summary>
        [Fact]
        public void ControlsYaml_NamesTheClausesAndAnnexAGroups()
        {
            string text = File.ReadAllText(Path.Combine(SkillDirectory(), "controls.yaml"));

            Assert.Contains("Clause 4.3", text);
            Assert.Contains("Clause 6.1.2", text);
            Assert.Contains("Clause 9.3", text);
            Assert.Contains("Annex A 5.9", text);
            Assert.Contains("Annex A 5.12", text);
            Assert.Contains("Annex A 8.2", text);
            Assert.Contains("Annex A 8.32", text);
        }

        /// <summary>
        /// The skill directory under the test output.
        /// </summary>
        /// <returns>The path.</returns>
        private static string SkillDirectory()
        {
            return Path.Combine(AppContext.BaseDirectory, "skills", "compliance", "iso27001");
        }
    }
}
