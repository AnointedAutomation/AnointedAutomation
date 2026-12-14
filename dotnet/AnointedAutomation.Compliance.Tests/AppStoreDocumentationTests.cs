// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Keeps the skill honest: every control id and title in the code catalog must appear in <c>controls.yaml</c> and in
    /// <c>SKILL.md</c>, and the skill must carry the readiness rules a fresh reader needs.
    /// </summary>
    public class AppStoreDocumentationTests
    {
        /// <summary>
        /// Every control in the code catalog has exactly one matching entry in <c>controls.yaml</c> with the same id,
        /// profile and title. The skill, the YAML and the auditor are three copies of one contract, so drift would make
        /// the documented check describe something the run does not do.
        /// </summary>
        [Fact]
        public void ControlsYaml_MatchesTheCodeCatalog()
        {
            List<YamlControl> documented = ReadControls();

            Assert.Equal(AppStoreControlCatalog.All.Count, documented.Count);
            foreach (AppStoreControlDefinition definition in AppStoreControlCatalog.All)
            {
                string profile = definition.profile == AppStoreProfile.Apple ? "apple" : "google";
                List<YamlControl> matches = documented.FindAll(
                    item => string.Equals(item.Id, definition.Id, StringComparison.Ordinal)
                        && string.Equals(item.Profile, profile, StringComparison.Ordinal));

                Assert.True(matches.Count == 1, "controls.yaml must list " + definition.Id + " once for " + profile + ".");
                Assert.Equal(definition.Title, matches[0].Title);
            }
        }

        /// <summary>
        /// The YAML declares both store profiles, their project signals and the store-console items, so an agent reading
        /// only the skill knows which files select a profile and what a person still has to do.
        /// </summary>
        [Fact]
        public void ControlsYaml_DeclaresBothProfilesAndConsoleOnlyItems()
        {
            string text = File.ReadAllText(Path.Combine(SkillDirectory(), "controls.yaml"));

            Assert.Contains("profiles:", text);
            Assert.Contains("store: Apple App Store", text);
            Assert.Contains("store: Google Play", text);
            Assert.Contains("project-signal: An Info.plist", text);
            Assert.Contains("project-signal: An AndroidManifest.xml", text);
            Assert.Contains("Age rating", text);
            Assert.Contains("Content rating questionnaire", text);
            Assert.Contains("console-only: true", text);
            Assert.Contains("readiness check, not a certification", text);
        }

        /// <summary>
        /// The skill names every control id the auditor can report, plus the status vocabulary, the two drafts and the
        /// fresh-chat test. This is what lets an agent in a fresh chat work from the skill alone instead of inventing
        /// control names that the run will never produce.
        /// </summary>
        [Fact]
        public void SkillNamesEveryControlAndTheReadinessRules()
        {
            string text = File.ReadAllText(Path.Combine(SkillDirectory(), "SKILL.md"));

            foreach (AppStoreControlDefinition definition in AppStoreControlCatalog.All)
            {
                Assert.Contains("`" + definition.Id + "`", text);
            }

            Assert.Contains("NeedsHumanEvidence", text);
            Assert.Contains("NotApplicable", text);
            Assert.Contains("Fresh-chat test", text);
            Assert.Contains("ApplePrivacyLabelDraft", text);
            Assert.Contains("GoogleDataSafetyDraft", text);
            Assert.Contains("readiness check, not an approval", text, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("apple-gaps", text);
            Assert.Contains("apple-clean", text);
        }

        /// <summary>
        /// The skill carries YAML front matter with a name and a description, which is what a skill loader needs to find
        /// it. A file without front matter loads as an anonymous document and cannot be selected by name.
        /// </summary>
        [Fact]
        public void SkillHasFrontMatter()
        {
            string[] lines = File.ReadAllLines(Path.Combine(SkillDirectory(), "SKILL.md"));

            Assert.True(lines.Length > 3);
            Assert.Equal("---", lines[0]);
            Assert.Contains("name: app-store-compliance", lines);
            Assert.Contains(lines, line => line.StartsWith("description: ", StringComparison.Ordinal));
        }

        /// <summary>
        /// The fixture roots the skill tells a fresh chat to audit really exist, so the fresh-chat test cannot rot into
        /// pointing at a deleted directory.
        /// </summary>
        [Fact]
        public void FreshChatTestFixturesExist()
        {
            string fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures", "appstore");

            Assert.True(Directory.Exists(Path.Combine(fixtures, "apple-gaps")));
            Assert.True(Directory.Exists(Path.Combine(fixtures, "apple-clean")));
            Assert.True(Directory.Exists(Path.Combine(fixtures, "android-gaps")));
            Assert.True(Directory.Exists(Path.Combine(fixtures, "android-clean")));
        }

        /// <summary>
        /// The path of the copied skill directory.
        /// </summary>
        /// <returns>The skill directory under the test output.</returns>
        private static string SkillDirectory()
        {
            return Path.Combine(AppContext.BaseDirectory, "skills", "compliance", "app-stores");
        }

        /// <summary>
        /// Reads the control entries from <c>controls.yaml</c>. The file is written for people and for this check, so
        /// the reader takes the three fields the catalog contract needs and ignores the prose fields.
        /// </summary>
        /// <returns>The documented controls, in file order.</returns>
        private static List<YamlControl> ReadControls()
        {
            string path = Path.Combine(SkillDirectory(), "controls.yaml");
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
                else if (current != null && trimmed.StartsWith("profile: ", StringComparison.Ordinal))
                {
                    current.Profile = trimmed.Substring("profile: ".Length).Trim();
                }
                else if (current != null && trimmed.StartsWith("title: ", StringComparison.Ordinal))
                {
                    current.Title = trimmed.Substring("title: ".Length).Trim();
                }
            }

            return controls;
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
            /// The store profile name.
            /// </summary>
            public string Profile { get; set; } = string.Empty;

            /// <summary>
            /// The control title.
            /// </summary>
            public string Title { get; set; } = string.Empty;
        }
    }
}
