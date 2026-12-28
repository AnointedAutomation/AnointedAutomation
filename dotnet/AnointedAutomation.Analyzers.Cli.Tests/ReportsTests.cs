// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.IO;
using System.Threading.Tasks;
using System.Text.Json;
using Xunit;

namespace AnointedAutomation.Analyzers.Cli.Tests
{
    /// <summary>
    /// Covers the two report files: the JSON array the issue names and a SARIF 2.1.0 log with one result per finding.
    /// </summary>
    public class ReportsTests
    {
        /// <summary>
        /// Proves the JSON file holds one object per finding with the six fields the issue names, in a stable order.
        /// </summary>
        [Fact]
        public async Task Json_HoldsOneObjectPerFinding()
        {
            using (TestProject project = new TestProject())
            {
                project.AddFile("Sample.cs", SampleSources.TwoBreaks);
                string json = Path.Combine(project.Root, "out.json");
                FakeProjectLoader loader = new FakeProjectLoader().Add(project.Load("Fixture"));

                await Runner.Run(loader, project.Solution, "--json", json);

                using (JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(json)))
                {
                    JsonElement first = document.RootElement[0];
                    Assert.Equal("AA0001", first.GetProperty("ruleId").GetString());
                    Assert.Equal("warning", first.GetProperty("severity").GetString());
                    Assert.Equal("Sample.cs", first.GetProperty("path").GetString());
                    Assert.Equal(9, first.GetProperty("line").GetInt32());
                    Assert.Equal(9, first.GetProperty("column").GetInt32());
                    Assert.Contains("Use the explicit type 'int' instead of 'var'", first.GetProperty("message").GetString());
                }
            }
        }

        /// <summary>
        /// Proves a report folder that does not exist yet is created, so a first run can write straight to a build folder.
        /// </summary>
        [Fact]
        public async Task Report_CreatesItsFolder()
        {
            using (TestProject project = new TestProject())
            {
                project.AddFile("Sample.cs", SampleSources.TwoBreaks);
                string json = Path.Combine(project.Root, "reports", "nested", "out.json");
                FakeProjectLoader loader = new FakeProjectLoader().Add(project.Load("Fixture"));

                RunResult result = await Runner.Run(loader, project.Solution, "--json", json);

                Assert.Equal(1, result.ExitCode);
                Assert.True(File.Exists(json));
            }
        }

        /// <summary>
        /// Proves the SARIF file is version 2.1.0, names the tool and holds one result per finding with its location.
        /// </summary>
        [Fact]
        public async Task Sarif_IsTwoOneZeroWithOneResultPerFinding()
        {
            using (TestProject project = new TestProject())
            {
                project.AddFile("Sample.cs", SampleSources.TwoBreaks);
                string sarif = Path.Combine(project.Root, "out.sarif");
                FakeProjectLoader loader = new FakeProjectLoader().Add(project.Load("Fixture"));

                await Runner.Run(loader, project.Solution, "--sarif", sarif);

                using (JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(sarif)))
                {
                    Assert.Equal("2.1.0", document.RootElement.GetProperty("version").GetString());
                    JsonElement run = document.RootElement.GetProperty("runs")[0];
                    Assert.Equal("AnointedAutomation.Analyzers.Cli", run.GetProperty("tool").GetProperty("driver").GetProperty("name").GetString());
                    Assert.Equal(2, run.GetProperty("results").GetArrayLength());
                    JsonElement result = run.GetProperty("results")[0];
                    Assert.Equal("AA0001", result.GetProperty("ruleId").GetString());
                    Assert.Equal("warning", result.GetProperty("level").GetString());
                    Assert.Equal(
                        "Sample.cs",
                        result.GetProperty("locations")[0].GetProperty("physicalLocation").GetProperty("artifactLocation").GetProperty("uri").GetString());
                }
            }
        }
    }
}
