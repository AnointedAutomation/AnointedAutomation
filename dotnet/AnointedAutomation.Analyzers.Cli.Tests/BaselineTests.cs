// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.IO;
using System.Threading.Tasks;
using System.Text.Json;
using Xunit;

namespace AnointedAutomation.Analyzers.Cli.Tests
{
    /// <summary>
    /// Covers the baseline: --write-baseline records the current findings and exits 0, --baseline then fails only on a
    /// finding the file does not hold.
    /// </summary>
    public class BaselineTests
    {
        /// <summary>
        /// Proves the baseline key leaves the line out: the same break still passes after the file changes above it.
        /// </summary>
        [Fact]
        public async Task Baseline_IgnoresALineShift()
        {
            using (TestProject project = new TestProject())
            {
                project.AddFile("Sample.cs", SampleSources.TwoBreaks);
                string baseline = Path.Combine(project.Root, "baseline.json");
                FakeProjectLoader loader = new FakeProjectLoader().Add(project.Load("Fixture"));
                await Runner.Run(loader, project.Solution, "--write-baseline", baseline);

                project.AddFile("Sample.cs", "// a new first line shifts every finding down\n" + SampleSources.TwoBreaks);
                RunResult gated = await Runner.Run(loader, project.Solution, "--baseline", baseline);

                Assert.Equal(0, gated.ExitCode);
            }
        }

        /// <summary>
        /// Proves a baseline that is not JSON stops the run, so a damaged file cannot turn the gate off.
        /// </summary>
        [Fact]
        public async Task InvalidJsonBaseline_Exits2()
        {
            using (TestProject project = new TestProject())
            {
                project.AddFile("Sample.cs", SampleSources.TwoBreaks);
                FakeProjectLoader loader = new FakeProjectLoader().Add(project.Load("Fixture"));
                string baseline = Path.Combine(project.Root, "broken.json");
                await File.WriteAllTextAsync(baseline, "{ not json");

                RunResult result = await Runner.Run(loader, project.Solution, "--baseline", baseline);

                Assert.Equal(2, result.ExitCode);
                Assert.Contains("The baseline could not be read", result.Error);
            }
        }

        /// <summary>
        /// Proves a missing baseline file is a usage error, never an empty backlog, so a typo cannot pass a run.
        /// </summary>
        [Fact]
        public async Task MissingBaseline_Exits2()
        {
            using (TestProject project = new TestProject())
            {
                project.AddFile("Sample.cs", SampleSources.TwoBreaks);
                FakeProjectLoader loader = new FakeProjectLoader().Add(project.Load("Fixture"));

                RunResult result = await Runner.Run(loader, project.Solution, "--baseline", Path.Combine(project.Root, "none.json"));

                Assert.Equal(2, result.ExitCode);
                Assert.Contains("The baseline file does not exist", result.Error);
            }
        }

        /// <summary>
        /// Proves a third break fails the gate and is the only finding reported, so the baseline keeps the old backlog
        /// quiet and a new break still stops a local hook.
        /// </summary>
        [Fact]
        public async Task ThirdBreak_IsTheOnlyNewFinding()
        {
            using (TestProject project = new TestProject())
            {
                project.AddFile("Sample.cs", SampleSources.TwoBreaks);
                string baseline = Path.Combine(project.Root, "baseline.json");
                string json = Path.Combine(project.Root, "out.json");
                FakeProjectLoader first = new FakeProjectLoader().Add(project.Load("Fixture"));
                await Runner.Run(first, project.Solution, "--write-baseline", baseline);

                // The second load rebuilds the compilation, so the new file is part of it.
                project.AddFile("Extra.cs", SampleSources.OneVarBreak);
                FakeProjectLoader second = new FakeProjectLoader().Add(project.Load("Fixture"));
                RunResult gated = await Runner.Run(second, project.Solution, "--baseline", baseline, "--json", json);

                Assert.Equal(1, gated.ExitCode);
                Assert.Contains("2 known, 1 new", gated.Output);
                using (JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(json)))
                {
                    Assert.Equal(1, document.RootElement.GetArrayLength());
                    Assert.Equal("Extra.cs", document.RootElement[0].GetProperty("path").GetString());
                    Assert.Equal("AA0001", document.RootElement[0].GetProperty("ruleId").GetString());
                }
            }
        }

        /// <summary>
        /// Proves that a baseline written from a run with findings makes the same run pass, so adoption can start from a
        /// backlog instead of turning every existing break red.
        /// </summary>
        [Fact]
        public async Task WriteThenGate_ExitsZero()
        {
            using (TestProject project = new TestProject())
            {
                project.AddFile("Sample.cs", SampleSources.TwoBreaks);
                string baseline = Path.Combine(project.Root, "baseline.json");
                FakeProjectLoader loader = new FakeProjectLoader().Add(project.Load("Fixture"));

                RunResult written = await Runner.Run(loader, project.Solution, "--write-baseline", baseline);
                RunResult gated = await Runner.Run(loader, project.Solution, "--baseline", baseline);

                Assert.Equal(0, written.ExitCode);
                Assert.Equal(0, gated.ExitCode);
                Assert.Contains("No new findings.", gated.Output);
            }
        }
    }
}
