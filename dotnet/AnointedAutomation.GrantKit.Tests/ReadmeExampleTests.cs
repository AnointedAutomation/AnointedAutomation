// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text.Json;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Rendering;
using AnointedAutomation.GrantKit.Templates;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>
    /// Proves the README and the llms files tell the truth: the quick start runs as written, the report the README
    /// shows is the bytes the renderer writes, the Candid statement and both Candid links are present, the second line
    /// is the faith line, and the package is in all three llms files at the version its project file declares.
    /// </summary>
    public sealed class ReadmeExampleTests
    {
        private const string PackageId = "AnointedAutomation.GrantKit";

        private const string PackageFolder = "dotnet/AnointedAutomation.GrantKit";

        private const string FaithLine = "Jesus is King ✝️";

        private const string MarkdownFence = "```markdown\n";

        /// <summary>
        /// Proves the README quick start compiles and writes a report: Markdown with a heading, the program-data value,
        /// the bank answer text, and no finding, so a reader who pastes the block gets output.
        /// </summary>
        [Fact]
        public void QuickStart_RunsAndProducesReport()
        {
            (string markdown, MappedReport report) = RunQuickStart();

            Assert.StartsWith("# ", markdown);
            Assert.Contains("We feed hungry neighbors.", markdown);
            Assert.Contains("Grace Table", markdown);
            Assert.Empty(report.Findings);
        }

        /// <summary>
        /// Proves the Markdown block the README prints under the quick start is the exact text the renderer writes, byte
        /// for byte, so the worked example cannot drift from the code it claims to show.
        /// </summary>
        [Fact]
        public void Readme_QuickStartOutputMatchesTheRenderedReport()
        {
            string readme = File.ReadAllText(Path.Combine(RepositoryRoot(), PackageFolder, "README.md"));

            int start = readme.IndexOf(MarkdownFence, StringComparison.Ordinal);
            Assert.True(start >= 0, "README.md has no markdown code block under the quick start.");
            start = start + MarkdownFence.Length;

            int end = readme.IndexOf("\n```", start, StringComparison.Ordinal);
            Assert.True(end > start, "the markdown code block in README.md is not closed.");
            string shown = readme.Substring(start, end - start + 1);

            (string rendered, _) = RunQuickStart();

            Assert.Equal(shown, rendered);
        }

        /// <summary>
        /// Proves the README states that Candid has no national common grant application and cites both Candid pages,
        /// so a reader can check the claim the kit is built on.
        /// </summary>
        [Fact]
        public void Readme_HasCandidStatementAndBothLinks()
        {
            string readme = File.ReadAllText(Path.Combine(RepositoryRoot(), PackageFolder, "README.md"));

            Assert.Contains("no national common grant application", readme);
            Assert.Contains("https://learning.candid.org/?p=145718", readme);
            Assert.Contains("https://developer.candid.org/docs/prepopulate-the-grant-application", readme);
            Assert.Contains("GrantKit never calls Candid and is not a Candid standard.", readme);
        }

        /// <summary>
        /// Proves the README carries the faith line as its second line, as every README in the repository does.
        /// </summary>
        [Fact]
        public void Readme_SecondLineIsJesusIsKing()
        {
            string readme = File.ReadAllText(Path.Combine(RepositoryRoot(), PackageFolder, "README.md"));
            string[] lines = readme.Split('\n');

            Assert.StartsWith("# ", lines[0]);
            Assert.True(lines.Length > 1);
            Assert.Equal(FaithLine, lines[1].TrimEnd('\r'));
        }

        /// <summary>
        /// Proves the package is listed in llms.txt, llms.md and llms.json at the version its project file declares,
        /// with a README link that resolves, so an agent reads the same facts a person does.
        /// </summary>
        [Fact]
        public void GrantKitLlms_ListsPackageInAllThreeFiles()
        {
            string root = RepositoryRoot();
            string project = File.ReadAllText(
                Path.Combine(root, PackageFolder, "AnointedAutomation.GrantKit.csproj"));
            const string versionOpen = "<Version>";
            int versionStart = project.IndexOf(versionOpen, StringComparison.Ordinal);
            Assert.True(versionStart >= 0, "AnointedAutomation.GrantKit.csproj declares no <Version>.");
            versionStart += versionOpen.Length;
            int versionEnd = project.IndexOf("</Version>", versionStart, StringComparison.Ordinal);
            Assert.True(versionEnd > versionStart, "AnointedAutomation.GrantKit.csproj has an empty <Version>.");
            string version = project.Substring(versionStart, versionEnd - versionStart);
            Assert.False(string.IsNullOrWhiteSpace(version), "AnointedAutomation.GrantKit.csproj has an empty <Version>.");

            string text = File.ReadAllText(Path.Combine(root, "llms.txt"));
            string? grantKitLine = null;
            foreach (string line in text.Split('\n'))
            {
                if (line.StartsWith("- [" + PackageId + "](", StringComparison.Ordinal))
                {
                    grantKitLine = line;
                    break;
                }
            }

            Assert.NotNull(grantKitLine);
            Assert.Contains("- [" + PackageId + "](", grantKitLine);
            Assert.Contains("Version " + version, grantKitLine);

            string markdown = File.ReadAllText(Path.Combine(root, "llms.md"));
            Assert.Contains("### " + PackageId + " " + version, markdown);

            string json = File.ReadAllText(Path.Combine(root, "llms.json"));
            using (JsonDocument document = JsonDocument.Parse(json))
            {
                JsonElement packages = document.RootElement.GetProperty("packages");
                bool found = false;
                foreach (JsonElement item in packages.EnumerateArray())
                {
                    string? id = item.GetProperty("id").GetString();
                    if (!string.Equals(id, PackageId, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    found = true;
                    Assert.Equal(version, item.GetProperty("version").GetString());
                    string? readmeItem = item.GetProperty("readme").GetString();
                    Assert.NotNull(readmeItem);
                    Assert.EndsWith("/" + PackageFolder + "/README.md", readmeItem);
                    Assert.True(File.Exists(Path.Combine(root, PackageFolder, "README.md")));
                }

                Assert.True(found, "llms.json has no " + PackageId + " package entry.");
            }
        }

        /// <summary>
        /// Runs the quick start in the README as written and returns the Markdown it writes with the report it mapped.
        /// </summary>
        /// <returns>The rendered Markdown and the mapped report.</returns>
        private static (string Markdown, MappedReport Report) RunQuickStart()
        {
            // Keep in step with README.md "Quick start".
            string templateYaml = @"schemaVersion: 1
id: example-foundation-annual
name: Example foundation annual report
sections:
  - id: organization
    title: Organization
    fields:
      - id: org-name
        label: Organization name
        type: text
        required: true
        source: organization.name
      - id: mission
        label: Mission statement
        type: text
        required: true
        bankTag: mission
        limit:
          max: 40
          unit: words";

            string programJson = @"{ ""organization"": { ""name"": ""Grace Table"" } }";

            ReportTemplate template = TemplateLoader.FromYaml(templateYaml);
            ProgramData data = ProgramData.FromJson(programJson);

            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(new Answer(
                "mission",
                "Mission statement",
                new string[] { "mission" },
                new AnswerVersion[]
                {
                    new AnswerVersion(
                        1,
                        "We feed hungry neighbors.",
                        "staff",
                        new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero),
                        null),
                },
                1,
                false));

            IGrantClock clock = new FixedGrantClock(new DateTimeOffset(2026, 12, 12, 0, 0, 0, TimeSpan.Zero));
            ReportMapper mapper = new ReportMapper(store, clock, 365);
            MappedReport report = mapper.Map(template, data, null);

            string markdown = new MarkdownRenderer().Render(template, report);

            return (markdown, report);
        }

        private static string RepositoryRoot()
        {
            string path = AppContext.BaseDirectory;
            while (!File.Exists(Path.Combine(path, "llms.json")))
            {
                DirectoryInfo? parent = Directory.GetParent(path);
                if (parent == null)
                {
                    throw new InvalidOperationException(
                        "No llms.json above " + AppContext.BaseDirectory + ", so the repository root was not found.");
                }

                path = parent.FullName;
            }

            return path;
        }
    }
}
