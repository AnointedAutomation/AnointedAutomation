// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Analyzers.Cli.Tests
{
    /// <summary>
    /// Covers the usage errors: a bad command exits 2 and prints the usage to stderr, and no default path is guessed.
    /// </summary>
    public class UsageTests
    {
        /// <summary>
        /// Proves --help prints the usage on the summary stream and succeeds, so the exit-code table is one command away.
        /// </summary>
        [Fact]
        public async Task Help_PrintsUsage()
        {
            FakeProjectLoader loader = new FakeProjectLoader();
            RunResult result = await Runner.Run(loader, "--help");

            Assert.Equal(0, result.ExitCode);
            Assert.Contains("The path is required", result.Output);
            Assert.Contains("3 no project loaded", result.Output);
        }

        /// <summary>
        /// Proves a path that does not exist is a usage error, not an empty run.
        /// </summary>
        [Fact]
        public async Task MissingFile_Exits2()
        {
            FakeProjectLoader loader = new FakeProjectLoader();
            RunResult result = await Runner.Run(loader, "missing.sln");

            Assert.Equal(2, result.ExitCode);
            Assert.Contains("The path does not exist", result.Error);
        }

        /// <summary>
        /// Proves a run with no path is a usage error instead of a sweep of the current folder.
        /// </summary>
        [Fact]
        public async Task NoPath_Exits2()
        {
            FakeProjectLoader loader = new FakeProjectLoader();
            RunResult result = await Runner.Run(loader, "--json", "out.json");

            Assert.Equal(2, result.ExitCode);
            Assert.Contains("No path was given", result.Error);
            Assert.Contains("anointed-analyze", result.Error);
        }

        /// <summary>
        /// Proves an unknown option is a usage error, so a typo cannot be read as a path.
        /// </summary>
        [Fact]
        public async Task UnknownFlag_Exits2()
        {
            FakeProjectLoader loader = new FakeProjectLoader();
            RunResult result = await Runner.Run(loader, "Fixture.sln", "--nope");

            Assert.Equal(2, result.ExitCode);
            Assert.Contains("Unknown option '--nope'", result.Error);
        }

        /// <summary>
        /// Proves an unknown rule id is a usage error that names the rules the package defines.
        /// </summary>
        [Fact]
        public async Task UnknownRule_Exits2()
        {
            FakeProjectLoader loader = new FakeProjectLoader();
            RunResult result = await Runner.Run(loader, "Fixture.sln", "--rules", "AA9999");

            Assert.Equal(2, result.ExitCode);
            Assert.Contains("The rule 'AA9999' is not an Anointed rule", result.Error);
            Assert.Contains("AA0007", result.Error);
        }
    }
}
