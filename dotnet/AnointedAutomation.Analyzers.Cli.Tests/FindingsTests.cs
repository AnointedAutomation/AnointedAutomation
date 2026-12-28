// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.IO;
using System.Threading.Tasks;
using System.Text.Json;
using Xunit;

namespace AnointedAutomation.Analyzers.Cli.Tests
{
    /// <summary>
    /// Covers what the tool reports: the two breaks of the fixture, a rule filter, excludes, generated code, the
    /// severity floor and the test-project exemption of AA0001.
    /// </summary>
    public class FindingsTests
    {
        /// <summary>
        /// Proves an excluded glob drops the finding of the matching file and leaves the others.
        /// </summary>
        [Fact]
        public async Task ExcludedGlob_DropsTheFile()
        {
            using (TestProject project = new TestProject())
            {
                project.AddFile("Sample.cs", SampleSources.TwoBreaks);
                project.AddFile("Extra.cs", SampleSources.OneVarBreak);
                string json = Path.Combine(project.Root, "out.json");
                FakeProjectLoader loader = new FakeProjectLoader().Add(project.Load("Fixture"));

                RunResult result = await Runner.Run(loader, project.Solution, "--rules", "AA0001", "--exclude", "**/Extra.cs", "--json", json);

                Assert.Equal(1, result.ExitCode);
                using (JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(json)))
                {
                    Assert.Equal(1, document.RootElement.GetArrayLength());
                    Assert.Equal("Sample.cs", document.RootElement[0].GetProperty("path").GetString());
                }
            }
        }

        /// <summary>
        /// Proves a finding in generated code is dropped, so the tool reports only what a developer can edit.
        /// </summary>
        [Fact]
        public async Task GeneratedCode_IsNotReported()
        {
            using (TestProject project = new TestProject())
            {
                project.AddFile("Report.g.cs", SampleSources.Generated);
                FakeProjectLoader loader = new FakeProjectLoader().Add(project.Load("Fixture"));

                RunResult result = await Runner.Run(loader, project.Solution);

                Assert.Equal(0, result.ExitCode);
                Assert.Contains("No findings.", result.Output);
            }
        }

        /// <summary>
        /// Proves --rules AA0007 runs one rule and reports its single finding.
        /// </summary>
        [Fact]
        public async Task OneRule_GivesOneFinding()
        {
            using (TestProject project = new TestProject())
            {
                project.AddFile("Sample.cs", SampleSources.TwoBreaks);
                string json = Path.Combine(project.Root, "out.json");
                FakeProjectLoader loader = new FakeProjectLoader().Add(project.Load("Fixture"));

                RunResult result = await Runner.Run(loader, project.Solution, "--rules", "AA0007", "--json", json);

                Assert.Equal(1, result.ExitCode);
                using (JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(json)))
                {
                    Assert.Equal(1, document.RootElement.GetArrayLength());
                    Assert.Equal("AA0007", document.RootElement[0].GetProperty("ruleId").GetString());
                }
            }
        }

        /// <summary>
        /// Proves a rule added after AA0007 can be selected and reports its finding, because the rule list comes from
        /// the analyzers and not from a list in the tool.
        /// </summary>
        [Fact]
        public async Task RuleBeyondRule7_GivesItsFinding()
        {
            using (TestProject project = new TestProject())
            {
                project.AddFile("Wide.cs", SampleSources.EightParameters);
                string json = Path.Combine(project.Root, "out.json");
                FakeProjectLoader loader = new FakeProjectLoader().Add(project.Load("Fixture"));

                RunResult result = await Runner.Run(loader, project.Solution, "--rules", "AA0019", "--json", json);

                Assert.Equal(1, result.ExitCode);
                using (JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(json)))
                {
                    Assert.Equal(1, document.RootElement.GetArrayLength());
                    Assert.Equal("AA0019", document.RootElement[0].GetProperty("ruleId").GetString());
                }
            }
        }

        /// <summary>
        /// Proves --severity error skips the warnings and succeeds when the project holds none.
        /// </summary>
        [Fact]
        public async Task SeverityError_SkipsWarnings()
        {
            using (TestProject project = new TestProject())
            {
                project.AddFile("Sample.cs", SampleSources.TwoBreaks);
                FakeProjectLoader loader = new FakeProjectLoader().Add(project.Load("Fixture"));

                RunResult result = await Runner.Run(loader, project.Solution, "--severity", "error");

                Assert.Equal(0, result.ExitCode);
            }
        }

        /// <summary>
        /// Proves the summary prints one line per rule and then the top files, so a run reads without the JSON file.
        /// </summary>
        [Fact]
        public async Task Summary_ListsEachRuleAndTopFiles()
        {
            using (TestProject project = new TestProject())
            {
                project.AddFile("Sample.cs", SampleSources.TwoBreaks);
                FakeProjectLoader loader = new FakeProjectLoader().Add(project.Load("Fixture"));

                RunResult result = await Runner.Run(loader, project.Solution);

                Assert.Contains("AA0001 1 finding in 1 file", result.Output);
                Assert.Contains("AA0007 1 finding in 1 file", result.Output);
                Assert.Contains("Top files:", result.Output);
                Assert.Contains("2  Sample.cs", result.Output);
            }
        }

        /// <summary>
        /// Proves a test project keeps <c>var</c> under AA0001's default, so only the casing break is reported.
        /// </summary>
        [Fact]
        public async Task TestProject_KeepsVar()
        {
            using (TestProject project = new TestProject())
            {
                project.AddFile("Sample.cs", SampleSources.TwoBreaks);
                string json = Path.Combine(project.Root, "out.json");
                FakeProjectLoader loader = new FakeProjectLoader().Add(project.Load("Fixture.Tests"));

                RunResult result = await Runner.Run(loader, project.Solution, "--json", json);

                Assert.Equal(1, result.ExitCode);
                using (JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(json)))
                {
                    Assert.Equal(1, document.RootElement.GetArrayLength());
                    Assert.Equal("AA0007", document.RootElement[0].GetProperty("ruleId").GetString());
                }
            }
        }

        /// <summary>
        /// Proves a project with one AA0001 break and one AA0007 break gives exactly those two findings and exits 1.
        /// </summary>
        [Fact]
        public async Task TwoBreaks_GivesTwoFindings()
        {
            using (TestProject project = new TestProject())
            {
                project.AddFile("Sample.cs", SampleSources.TwoBreaks);
                string json = Path.Combine(project.Root, "out.json");
                FakeProjectLoader loader = new FakeProjectLoader().Add(project.Load("Fixture"));

                RunResult result = await Runner.Run(loader, project.Solution, "--json", json);

                Assert.Equal(1, result.ExitCode);
                using (JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(json)))
                {
                    Assert.Equal(2, document.RootElement.GetArrayLength());
                    Assert.Equal("AA0001", document.RootElement[0].GetProperty("ruleId").GetString());
                    Assert.Equal("AA0007", document.RootElement[1].GetProperty("ruleId").GetString());
                    Assert.Equal("warning", document.RootElement[0].GetProperty("severity").GetString());
                    Assert.Equal("Sample.cs", document.RootElement[0].GetProperty("path").GetString());
                }
            }
        }
    }
}
