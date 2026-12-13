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
    /// Proves the README and the llms files tell the truth: the quick start runs as written, the Candid statement and
    /// both Candid links are present, the second line is the faith line, and the package is in all three llms files at
    /// the version its project file declares.
    /// </summary>
    public sealed class ReadmeExampleTests
    {
        private const string PackageId = "AnointedAutomation.GrantKit";

        private const string PackageFolder = "dotnet/AnointedAutomation.GrantKit";

        private const string FaithLine = "Jesus is King ✝️";

        /// <summary>
        /// Proves the README quick start compiles and writes the report the README shows: Markdown with a heading and
        /// the mission text the bank answer holds.
        /// </summary>
        [Fact]
        public void QuickStart_RunsAndProducesReport()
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

            Assert.StartsWith("# ", markdown);
            Assert.Contains("We feed hungry neighbors.", markdown);
            Assert.Contains("Grace Table", markdown);
            Assert.Empty(report.Findings);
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
            Assert.Contains("<Version>1.0.0</Version>", project);

            string text = File.ReadAllText(Path.Combine(root, "llms.txt"));
            Assert.Contains("- [" + PackageId + "](", text);
            Assert.Contains("Version 1.0.0", text);

            string markdown = File.ReadAllText(Path.Combine(root, "llms.md"));
            Assert.Contains("### " + PackageId + " 1.0.0", markdown);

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
                    Assert.Equal("1.0.0", item.GetProperty("version").GetString());
                    string? readme = item.GetProperty("readme").GetString();
                    Assert.NotNull(readme);
                    Assert.EndsWith("/" + PackageFolder + "/README.md", readme);
                    Assert.True(File.Exists(Path.Combine(root, PackageFolder, "README.md")));
                }

                Assert.True(found, "llms.json has no " + PackageId + " package entry.");
            }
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
