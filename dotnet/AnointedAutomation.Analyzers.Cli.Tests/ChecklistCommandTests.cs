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
        public async Task Checklist_AllMet_Exits0()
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
        public async Task Checklist_AllowedNa_Exits0()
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
        public async Task Checklist_BadNaReason_Exits1()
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
        public async Task Checklist_MissingLine_Exits1()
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
