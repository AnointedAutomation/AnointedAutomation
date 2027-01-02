// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.RegularExpressions;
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
        /// Proves a violating consumer fails in strict mode, reports AA1001 and AA1014 as errors and carries only
        /// AA10xx ids, so no AnointedAutomation.Analyzers id appears beside the ownership diagnostics. The property is
        /// set in the consumer csproj and the packed targets are imported after the project body.
        /// </summary>
        [Fact]
        public void Violation_Fails_WithAA1001AndAA1014()
        {
            DotnetBuildResult result = DotnetBuildRunner.BuildStrictConsumer("Violation", "true");

            Assert.NotEqual(0, result.ExitCode);
            Assert.Contains("error AA1001", result.AllOutput);
            Assert.Contains("error AA1014", result.AllOutput);

            MatchCollection ids = Regex.Matches(result.AllOutput, @"\bAA\d{4}\b");
            Assert.NotEmpty(ids);
            foreach (Match id in ids)
            {
                Assert.StartsWith("AA10", id.Value, StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// Proves the same violating consumer builds in non-strict mode while still reporting AA1001 and AA1014 as warnings.
        /// </summary>
        [Fact]
        public void Violation_NotStrict_BuildsWithWarnings()
        {
            DotnetBuildResult result = DotnetBuildRunner.BuildStrictConsumer("Violation", "false");

            Assert.True(result.ExitCode == 0, result.AllOutput);
            Assert.Contains("warning AA1001", result.AllOutput);
            Assert.Contains("warning AA1014", result.AllOutput);
        }
    }
}
