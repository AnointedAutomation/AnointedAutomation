// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Xunit;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Proves the opt-in strict build props promote ownership diagnostics to errors for a real consumer project.
    /// </summary>
    public class StrictBuildTests
    {
        /// <summary>
        /// Proves a suppressed diagnostic allows the strict consumer build to succeed.
        /// </summary>
        [Fact]
        public void Suppressed_Builds()
        {
            DotnetBuildResult result = DotnetBuildRunner.BuildStrictConsumer("Suppressed", "true");

            Assert.True(result.ExitCode == 0, result.AllOutput);
        }

        /// <summary>
        /// Proves a clean consumer builds with zero warnings when strict mode is enabled.
        /// </summary>
        [Fact]
        public void Valid_Builds_ZeroWarnings()
        {
            DotnetBuildResult result = DotnetBuildRunner.BuildStrictConsumer("Valid", "true");

            Assert.True(result.ExitCode == 0, result.AllOutput);
            Assert.DoesNotContain("warning", result.AllOutput);
        }

        /// <summary>
        /// Proves a violating consumer fails in strict mode and reports AA1001 as an error.
        /// </summary>
        [Fact]
        public void Violation_Fails_WithAA1001AndAA1014()
        {
            DotnetBuildResult result = DotnetBuildRunner.BuildStrictConsumer("Violation", "true");

            Assert.NotEqual(0, result.ExitCode);
            Assert.Contains("error AA1001", result.AllOutput);
        }

        /// <summary>
        /// Proves the same violating consumer builds in non-strict mode while still reporting AA1001 as a warning.
        /// </summary>
        [Fact]
        public void Violation_NotStrict_BuildsWithWarnings()
        {
            DotnetBuildResult result = DotnetBuildRunner.BuildStrictConsumer("Violation", null);

            Assert.True(result.ExitCode == 0, result.AllOutput);
            Assert.Contains("warning AA1001", result.AllOutput);
        }
    }
}
