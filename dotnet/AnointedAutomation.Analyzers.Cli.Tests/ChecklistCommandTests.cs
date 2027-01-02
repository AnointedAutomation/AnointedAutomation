// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Analyzers.Cli.Tests
{
    /// <summary>Proves --checklist validates the 32-method checklist.</summary>
    public class ChecklistCommandTests
    {
        [Fact]
        public async Task Checklist_01_AllMet_Exits0()
        {
            string path = Path.Combine(Path.GetTempPath(), "checklist-" + Guid.NewGuid().ToString("N") + ".md");
            await File.WriteAllTextAsync(path, All("Met: evidence"));
            try
            {
                RunResult result = await Runner.Run(new FakeProjectLoader(), "--checklist", path);
                Assert.Equal(0, result.ExitCode);
                Assert.Contains("failed: 0", result.Output);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public async Task Checklist_02_AllowedNa_Exits0()
        {
            string path = Path.Combine(Path.GetTempPath(), "checklist-" + Guid.NewGuid().ToString("N") + ".md");
            string text = All("Met: evidence").Replace("[ ] A3 red-then-green for bug fixes Met: evidence", "[ ] A3 red-then-green for bug fixes N/A: new code with no bug");
            await File.WriteAllTextAsync(path, text);
            try
            {
                RunResult result = await Runner.Run(new FakeProjectLoader(), "--checklist", path);
                Assert.Equal(0, result.ExitCode);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public async Task Checklist_03_BadNaReason_Exits1()
        {
            string path = Path.Combine(Path.GetTempPath(), "checklist-" + Guid.NewGuid().ToString("N") + ".md");
            await File.WriteAllTextAsync(path, All("Met: evidence").Replace("A3 falsifiable assertions? no", "A3")); // noop
            string text = All("Met: evidence").Replace("[ ] A3 red-then-green for bug fixes Met: evidence", "[ ] A3 red-then-green for bug fixes N/A: because lazy");
            await File.WriteAllTextAsync(path, text);
            try
            {
                RunResult result = await Runner.Run(new FakeProjectLoader(), "--checklist", path);
                Assert.Equal(1, result.ExitCode);
                Assert.Contains("N/A reason is not allowed", result.Output);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public async Task Checklist_04_MissingLine_Exits1()
        {
            string path = Path.Combine(Path.GetTempPath(), "checklist-" + Guid.NewGuid().ToString("N") + ".md");
            await File.WriteAllTextAsync(path, All("Met: evidence").Replace("[ ] A1 falsifiable assertions Met: evidence\n", ""));
            try
            {
                RunResult result = await Runner.Run(new FakeProjectLoader(), "--checklist", path);
                Assert.Equal(1, result.ExitCode);
                Assert.Contains("A1", result.Output);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public async Task Checklist_05_NaNever_Exits1()
        {
            string path = Path.Combine(Path.GetTempPath(), "checklist-" + Guid.NewGuid().ToString("N") + ".md");
            string text = All("Met: evidence").Replace("[ ] A1 falsifiable assertions Met: evidence", "[ ] A1 falsifiable assertions N/A: never");
            await File.WriteAllTextAsync(path, text);
            try
            {
                RunResult result = await Runner.Run(new FakeProjectLoader(), "--checklist", path);
                Assert.Equal(1, result.ExitCode);
                Assert.Contains("N/A reason is not allowed", result.Output);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public async Task Checklist_06_NotMet_Exits1()
        {
            string path = Path.Combine(Path.GetTempPath(), "checklist-" + Guid.NewGuid().ToString("N") + ".md");
            string text = All("Met: evidence").Replace("[ ] A1 falsifiable assertions Met: evidence", "[ ] A1 falsifiable assertions Not Met: no tests written");
            await File.WriteAllTextAsync(path, text);
            try
            {
                RunResult result = await Runner.Run(new FakeProjectLoader(), "--checklist", path);
                Assert.Equal(1, result.ExitCode);
                Assert.Contains("A1", result.Output);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public async Task Checklist_07_MultipleItemsOneLine_Unmarked_Exits1()
        {
            string path = Path.Combine(Path.GetTempPath(), "checklist-" + Guid.NewGuid().ToString("N") + ".md");
            string line = "[ ] A1 falsifiable assertions  - [ ] A2 severe inputs  - [ ] A3 red-then-green for bug fixes  - [ ] A4 risk-first Met: evidence";
            string text = line + "\n"
                + All("Met: evidence")
                    .Replace("[ ] A1 falsifiable assertions Met: evidence\n", "")
                    .Replace("[ ] A2 severe inputs Met: evidence\n", "")
                    .Replace("[ ] A3 red-then-green for bug fixes Met: evidence\n", "")
                    .Replace("[ ] A4 risk-first Met: evidence\n", "");
            await File.WriteAllTextAsync(path, text);
            try
            {
                RunResult result = await Runner.Run(new FakeProjectLoader(), "--checklist", path);
                Assert.Equal(1, result.ExitCode);
                Assert.Contains("A1: Line must be marked", result.Output);
                Assert.Contains("A2: Line must be marked", result.Output);
                Assert.Contains("A3: Line must be marked", result.Output);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public async Task Checklist_08_MarkdownLinkEvidence_Exits0()
        {
            string path = Path.Combine(Path.GetTempPath(), "checklist-" + Guid.NewGuid().ToString("N") + ".md");
            string text = All("Met: evidence").Replace("Met: evidence", "Met: [report](https://example.com/r.png)");
            await File.WriteAllTextAsync(path, text);
            try
            {
                RunResult result = await Runner.Run(new FakeProjectLoader(), "--checklist", path);
                Assert.Equal(0, result.ExitCode);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public async Task Checklist_09_MetWithoutEvidence_Exits1()
        {
            string path = Path.Combine(Path.GetTempPath(), "checklist-" + Guid.NewGuid().ToString("N") + ".md");
            string text = All("Met: evidence").Replace("Met: evidence", "Met");
            await File.WriteAllTextAsync(path, text);
            try
            {
                RunResult result = await Runner.Run(new FakeProjectLoader(), "--checklist", path);
                Assert.Equal(1, result.ExitCode);
                Assert.Contains("Met requires evidence", result.Output);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public async Task Checklist_10_UnwritableJson_Exits2()
        {
            string path = Path.Combine(Path.GetTempPath(), "checklist-" + Guid.NewGuid().ToString("N") + ".md");
            string json = Path.Combine(Path.GetTempPath(), "no-such-dir-" + Guid.NewGuid().ToString("N"), "out.json");
            await File.WriteAllTextAsync(path, All("Met: evidence"));
            try
            {
                RunResult result = await Runner.Run(new FakeProjectLoader(), "--checklist", path, "--json", json);
                Assert.Equal(2, result.ExitCode);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public async Task Checklist_11_MissingChecklist_Exits2()
        {
            RunResult result = await Runner.Run(new FakeProjectLoader(), "--checklist", Path.Combine(Path.GetTempPath(), "missing-" + Guid.NewGuid().ToString("N") + ".md"));
            Assert.Equal(2, result.ExitCode);
        }

        [Fact]
        public async Task Checklist_12_AllowlistMissing_Exits2()
        {
            string path = Path.Combine(Path.GetTempPath(), "checklist-" + Guid.NewGuid().ToString("N") + ".md");
            string allow = Path.Combine(Path.GetTempPath(), "allow-" + Guid.NewGuid().ToString("N") + ".txt");
            await File.WriteAllTextAsync(path, All("Met: evidence"));
            try
            {
                RunResult result = await Runner.Run(new FakeProjectLoader(), "--checklist", path, "--checklist-allowlist", allow);
                Assert.Equal(2, result.ExitCode);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public async Task Checklist_13_JsonAndSarif_WritesOutputs_Exits0()
        {
            string path = Path.Combine(Path.GetTempPath(), "checklist-" + Guid.NewGuid().ToString("N") + ".md");
            string json = Path.Combine(Path.GetTempPath(), "out-" + Guid.NewGuid().ToString("N") + ".json");
            string sarif = Path.Combine(Path.GetTempPath(), "out-" + Guid.NewGuid().ToString("N") + ".sarif");
            await File.WriteAllTextAsync(path, All("Met: evidence"));
            try
            {
                RunResult result = await Runner.Run(new FakeProjectLoader(), "--checklist", path, "--json", json, "--sarif", sarif);
                Assert.Equal(0, result.ExitCode);
                Assert.True(File.Exists(json));
                Assert.True(File.Exists(sarif));
            }
            finally
            {
                File.Delete(path);
                File.Delete(json);
                File.Delete(sarif);
            }
        }

        [Fact]
        public async Task Checklist_14_ChecklistWithProjectPath_Exits2()
        {
            string path = Path.Combine(Path.GetTempPath(), "checklist-" + Guid.NewGuid().ToString("N") + ".md");
            await File.WriteAllTextAsync(path, All("Met: evidence"));
            try
            {
                RunResult result = await Runner.Run(new FakeProjectLoader(), "--checklist", path, "SomeProject.csproj");
                Assert.Equal(2, result.ExitCode);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public async Task Checklist_15_EmptyAllowlist_Exits2()
        {
            string path = Path.Combine(Path.GetTempPath(), "checklist-" + Guid.NewGuid().ToString("N") + ".md");
            string allow = Path.Combine(Path.GetTempPath(), "allow-" + Guid.NewGuid().ToString("N") + ".txt");
            await File.WriteAllTextAsync(path, All("Met: evidence"));
            await File.WriteAllTextAsync(allow, string.Empty);
            try
            {
                RunResult result = await Runner.Run(new FakeProjectLoader(), "--checklist", path, "--checklist-allowlist", allow);
                Assert.Equal(2, result.ExitCode);
            }
            finally
            {
                File.Delete(path);
                File.Delete(allow);
            }
        }

        [Fact]
        public async Task Checklist_16_UnmarkedLine_Exits1()
        {
            string path = Path.Combine(Path.GetTempPath(), "checklist-" + Guid.NewGuid().ToString("N") + ".md");
            string text = All("Met: evidence").Replace("[ ] A1 falsifiable assertions Met: evidence\n", "[ ] A1 falsifiable assertions\n");
            await File.WriteAllTextAsync(path, text);
            try
            {
                RunResult result = await Runner.Run(new FakeProjectLoader(), "--checklist", path);
                Assert.Equal(1, result.ExitCode);
                Assert.Contains("A1: Line must be marked", result.Output);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public async Task Checklist_17_CustomAllowlist_Exits0()
        {
            string path = Path.Combine(Path.GetTempPath(), "checklist-" + Guid.NewGuid().ToString("N") + ".md");
            string allow = Path.Combine(Path.GetTempPath(), "allow-" + Guid.NewGuid().ToString("N") + ".txt");
            string text = All("Met: evidence").Replace("[ ] A2 severe inputs Met: evidence", "[ ] A2 severe inputs N/A: branchless code");
            await File.WriteAllTextAsync(path, text);
            await File.WriteAllTextAsync(allow, "branchless code\n");
            try
            {
                RunResult result = await Runner.Run(new FakeProjectLoader(), "--checklist", path, "--checklist-allowlist", allow);
                Assert.Equal(0, result.ExitCode);
            }
            finally
            {
                File.Delete(path);
                File.Delete(allow);
            }
        }

        private static string All(string mark)
        {
            return "[ ] A1 falsifiable assertions " + mark + "\n"
                + "[ ] A2 severe inputs " + mark + "\n"
                + "[ ] A3 red-then-green for bug fixes " + mark + "\n"
                + "[ ] A4 risk-first " + mark + "\n"
                + "[ ] A5 no padding tests " + mark + "\n"
                + "[ ] A6 minimal trusted auxiliaries " + mark + "\n"
                + "[ ] A7 no skips or loosened asserts " + mark + "\n"
                + "[ ] B1 one-factor pairs " + mark + "\n"
                + "[ ] B2 varied class members " + mark + "\n"
                + "[ ] B3 components plus composition " + mark + "\n"
                + "[ ] B4 ranges for quantitative relations " + mark + "\n"
                + "[ ] B5 full isolation, random order " + mark + "\n"
                + "[ ] C1 diff line and branch coverage " + mark + "\n"
                + "[ ] C2 MC/DC on compound decisions " + mark + "\n"
                + "[ ] C3 every def asserted " + mark + "\n"
                + "[ ] C4 mutation score at threshold on changed code " + mark + "\n"
                + "[ ] C5 characterization before refactor, regression per bug " + mark + "\n"
                + "[ ] D1 partitions " + mark + "\n"
                + "[ ] D2 3-value boundaries " + mark + "\n"
                + "[ ] D3 decision tables " + mark + "\n"
                + "[ ] D4 state transitions incl. invalid " + mark + "\n"
                + "[ ] D5 pairwise for 3+ params " + mark + "\n"
                + "[ ] D6 property tests for invariants " + mark + "\n"
                + "[ ] D7 metamorphic where no oracle " + mark + "\n"
                + "[ ] E1 assert the claimed behavior " + mark + "\n"
                + "[ ] E2 explicit tolerances and units " + mark + "\n"
                + "[ ] E3 deterministic, repeated runs " + mark + "\n"
                + "[ ] E4 two methods for critical code " + mark + "\n"
                + "[ ] E5 independent expected values " + mark + "\n"
                + "[ ] F1 pre/post/invariant tests " + mark + "\n"
                + "[ ] F2 model-derived tests " + mark + "\n"
                + "[ ] F3 differential for replacements " + mark + "\n";
        }
    }
}
