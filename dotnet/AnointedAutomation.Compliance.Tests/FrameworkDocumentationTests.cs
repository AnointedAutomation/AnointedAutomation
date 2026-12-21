// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Keeps the SOC 2, ISO 27001 and HIPAA skills honest: every control id and title in a code catalog must appear in
    /// that framework's <c>controls.yaml</c> and <c>SKILL.md</c>, and the shared evidence skill must name every shared
    /// check. A reader in a fresh chat must never see a control the run cannot produce.
    /// </summary>
    public class FrameworkDocumentationTests
    {

        /// <summary>
        /// Each YAML declares its framework, its sources, the shared evidence document and at least one human evidence
        /// control. A skill without those cannot tell a reader which documents a person still has to supply.
        /// </summary>
        /// <param name="framework">The skill directory name.</param>
        [Theory]
        [InlineData("soc2", "Soc2")]
        [InlineData("iso27001", "Iso27001")]
        [InlineData("hipaa", "Hipaa")]
        public void ControlsYaml_DeclaresFrameworkSourcesAndHumanEvidence(string framework, string frameworkName)
        {
            string text = File.ReadAllText(Path.Combine(SkillDirectory(framework), "controls.yaml"));

            Assert.Contains("framework: " + frameworkName, text);
            Assert.Contains("sources:", text);
            Assert.Contains("shared-evidence: skills/compliance/shared/SKILL.md", text);
            Assert.Contains("human-evidence: true", text);
            Assert.Contains("readiness check, not a certification", text);
            Assert.Contains("accredited", text);
        }
        /// <summary>
        /// Every catalog control has exactly one matching YAML entry with the same id, title and human evidence flag.
        /// The skill, the YAML and the auditor are three copies of one contract, so drift would make the documented
        /// check describe something the run does not do.
        /// </summary>
        /// <param name="framework">The skill directory name.</param>
        [Theory]
        [InlineData("soc2")]
        [InlineData("iso27001")]
        [InlineData("hipaa")]
        public void ControlsYaml_MatchesTheCodeCatalog(string framework)
        {
            List<YamlControl> documented = ReadControls(framework);
            IReadOnlyList<FrameworkControlDefinition> catalog = Catalog(framework);

            Assert.Equal(catalog.Count, documented.Count);
            foreach (FrameworkControlDefinition definition in catalog)
            {
                List<YamlControl> matches = documented.FindAll(
                    item => string.Equals(item.Id, definition.Id, StringComparison.Ordinal));

                Assert.True(matches.Count == 1, framework + "/controls.yaml must list " + definition.Id + " exactly once.");
                Assert.Equal(definition.Title, matches[0].Title);
                Assert.Equal(definition.NeedsHumanEvidence, matches[0].NeedsHumanEvidence);
            }
        }

        /// <summary>
        /// The fixture roots the skills tell a fresh chat to audit really exist, so the fresh-chat test cannot rot into
        /// pointing at a deleted directory.
        /// </summary>
        [Fact]
        public void FreshChatTestFixturesExist()
        {
            string fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures", "frameworks");

            Assert.True(Directory.Exists(Path.Combine(fixtures, "gaps")));
            Assert.True(Directory.Exists(Path.Combine(fixtures, "clean")));
        }

        /// <summary>
        /// The shared evidence skill names every shared check in its YAML, so an agent reading only the shared skill
        /// knows which collector each check id comes from and which statuses it can return.
        /// </summary>
        [Fact]
        public void SharedSkillNamesEverySharedCheck()
        {
            string directory = Path.Combine(AppContext.BaseDirectory, "skills", "compliance", "shared");
            string yaml = File.ReadAllText(Path.Combine(directory, "controls.yaml"));
            string skill = File.ReadAllText(Path.Combine(directory, "SKILL.md"));

            List<string> ids = ReadIds(yaml);
            Assert.NotEmpty(ids);
            foreach (string id in ids)
            {
                Assert.Contains("`" + id + "`", skill);
            }

            Assert.Contains("not a certification", skill);
            Assert.Contains("NeedsHumanEvidence", skill);
            Assert.Contains("data-inventory.yaml", skill);
        }

        /// <summary>
        /// Each skill carries YAML front matter with a name and a description, which is what a skill loader needs to
        /// find it. A file without front matter loads as an anonymous document and cannot be selected by name.
        /// </summary>
        /// <param name="framework">The skill directory name.</param>
        [Theory]
        [InlineData("soc2")]
        [InlineData("iso27001")]
        [InlineData("hipaa")]
        public void SkillHasFrontMatter(string framework)
        {
            string[] lines = File.ReadAllLines(Path.Combine(SkillDirectory(framework), "SKILL.md"));

            Assert.True(lines.Length > 3);
            Assert.Equal("---", lines[0]);
            Assert.Contains(lines, line => line.StartsWith("name: ", StringComparison.Ordinal));
            Assert.Contains(lines, line => line.StartsWith("description: ", StringComparison.Ordinal));
        }

        /// <summary>
        /// Each skill names every control id the auditor can report, the status vocabulary, the run entry point, the
        /// readiness rule and the fresh-chat test. This is what lets an agent in a fresh chat work from the skill alone
        /// instead of inventing control names the run will never produce.
        /// </summary>
        /// <param name="framework">The skill directory name.</param>
        [Theory]
        [InlineData("soc2")]
        [InlineData("iso27001")]
        [InlineData("hipaa")]
        public void SkillNamesEveryControlAndTheReadinessRules(string framework)
        {
            string text = File.ReadAllText(Path.Combine(SkillDirectory(framework), "SKILL.md"));

            foreach (FrameworkControlDefinition definition in Catalog(framework))
            {
                Assert.Contains("`" + definition.Id + "`", text);
            }

            Assert.Contains("NeedsHumanEvidence", text);
            Assert.Contains("NotApplicable", text);
            Assert.Contains("Fresh-chat test", text);
            Assert.Contains("readiness check, not a certification", text);
            Assert.Contains("accredited", text);
            Assert.Contains("Fixtures/frameworks/gaps", text);
            Assert.Contains("Fixtures/frameworks/clean", text);
            Assert.Contains("shared/SKILL.md", text);
            Assert.Contains("anointed-compliance run", text);
        }

        /// <summary>
        /// The catalog for a framework.
        /// </summary>
        /// <param name="framework">The framework name.</param>
        /// <returns>The catalog.</returns>
        private static IReadOnlyList<FrameworkControlDefinition> Catalog(string framework)
        {
            switch (framework)
            {
                case "soc2":
                    return Soc2ControlCatalog.All;
                case "iso27001":
                    return Iso27001ControlCatalog.All;
                case "hipaa":
                    return HipaaControlCatalog.All;
                default:
                    throw new ArgumentOutOfRangeException(nameof(framework), framework, "Unknown framework.");
            }
        }

        /// <summary>
        /// Reads the control entries from a framework's <c>controls.yaml</c>. The file is written for people and for
        /// this check, so the reader takes the three fields the catalog contract needs and ignores the prose fields.
        /// </summary>
        /// <param name="framework">The skill directory name.</param>
        /// <returns>The documented controls, in file order.</returns>
        private static List<YamlControl> ReadControls(string framework)
        {
            string path = Path.Combine(SkillDirectory(framework), "controls.yaml");
            List<YamlControl> controls = new List<YamlControl>();
            YamlControl? current = null;
            bool inControls = false;
            foreach (string line in File.ReadAllLines(path))
            {
                if (line.Trim().Length == 0)
                {
                    continue;
                }

                if (!line.StartsWith(" ", StringComparison.Ordinal))
                {
                    inControls = line.StartsWith("controls:", StringComparison.Ordinal);
                    current = null;
                    continue;
                }

                if (!inControls)
                {
                    continue;
                }

                string trimmed = line.Trim();
                if (trimmed.StartsWith("- id: ", StringComparison.Ordinal))
                {
                    current = new YamlControl { Id = trimmed.Substring("- id: ".Length).Trim() };
                    controls.Add(current);
                }
                else if (current != null && trimmed.StartsWith("title: ", StringComparison.Ordinal))
                {
                    current.Title = trimmed.Substring("title: ".Length).Trim();
                }
                else if (current != null && trimmed.StartsWith("human-evidence: ", StringComparison.Ordinal))
                {
                    current.NeedsHumanEvidence = string.Equals(
                        trimmed.Substring("human-evidence: ".Length).Trim(),
                        "true",
                        StringComparison.Ordinal);
                }
            }

            return controls;
        }

        /// <summary>
        /// Reads the <c>- id:</c> values from a YAML file.
        /// </summary>
        /// <param name="yaml">The YAML text.</param>
        /// <returns>The ids, in file order.</returns>
        private static List<string> ReadIds(string yaml)
        {
            List<string> ids = new List<string>();
            foreach (string line in yaml.Split('\n'))
            {
                string trimmed = line.Trim();
                if (trimmed.StartsWith("- id: ", StringComparison.Ordinal))
                {
                    ids.Add(trimmed.Substring("- id: ".Length).Trim());
                }
            }

            return ids;
        }

        /// <summary>
        /// The skill directory under the test output.
        /// </summary>
        /// <param name="framework">The skill directory name.</param>
        /// <returns>The path.</returns>
        private static string SkillDirectory(string framework)
        {
            return Path.Combine(AppContext.BaseDirectory, "skills", "compliance", framework);
        }

        /// <summary>
        /// One control as read from the YAML.
        /// </summary>
        private sealed class YamlControl
        {
            /// <summary>
            /// The control id.
            /// </summary>
            public string Id { get; set; } = string.Empty;

            /// <summary>
            /// Whether the control needs human evidence.
            /// </summary>
            public bool NeedsHumanEvidence { get; set; }

            /// <summary>
            /// The control title.
            /// </summary>
            public string Title { get; set; } = string.Empty;
        }
    }
}
