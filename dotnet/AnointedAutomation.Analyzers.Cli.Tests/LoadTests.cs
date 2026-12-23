// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Analyzers.Cli.Tests
{
    /// <summary>
    /// Covers a load that fails: one unloadable project is logged with its path and skipped, and a run with no project
    /// at all exits 3.
    /// </summary>
    public class LoadTests
    {
        /// <summary>
        /// Proves a run where no project loaded exits 3 and says so, instead of reporting no findings and passing.
        /// </summary>
        [Fact]
        public async Task NoLoadedProject_Exits3()
        {
            using (TestProject project = new TestProject())
            {
                FakeProjectLoader loader = new FakeProjectLoader()
                    .AddFailure("/repo/Broken/Broken.csproj: the project file could not be loaded.");

                RunResult result = await Runner.Run(loader, project.Solution);

                Assert.Equal(3, result.ExitCode);
                Assert.Contains("No project could be loaded", result.Error);
            }
        }

        /// <summary>
        /// Proves an unloadable project is named on stderr and skipped while the loaded project is still analyzed.
        /// </summary>
        [Fact]
        public async Task UnloadableProject_IsLoggedAndSkipped()
        {
            using (TestProject project = new TestProject())
            {
                project.AddFile("Sample.cs", SampleSources.TwoBreaks);
                FakeProjectLoader loader = new FakeProjectLoader()
                    .Add(project.Load("Fixture"))
                    .AddFailure("/repo/Broken/Broken.csproj: the project file could not be loaded.");

                RunResult result = await Runner.Run(loader, project.Solution);

                Assert.Equal(1, result.ExitCode);
                Assert.Contains("/repo/Broken/Broken.csproj", result.Error);
                Assert.Contains("skipped", result.Output);
            }
        }
    }
}
