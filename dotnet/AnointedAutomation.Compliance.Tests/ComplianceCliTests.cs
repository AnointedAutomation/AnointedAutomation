// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text.Json;
using AnointedAutomation.Compliance.Cli;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Exercises the command line the GitHub Action runs: the parser, the report files, the exit codes and the baseline
    /// that turns a pull request gate into "fail on a new Fail only".
    /// </summary>
    public class ComplianceCliTests
    {
        /// <summary>
        /// A complete run command parses into every option, so the action can pass a framework, a root, both reports, a
        /// baseline and a failure rule in one call.
        /// </summary>
        [Fact]
        public void TryParse_AcceptsACompleteRun()
        {
            bool parsed = ComplianceCommand.TryParse(
                new[]
                {
                    "run", "--framework", "iso27001", "--path", "/repo", "--json", "run.json", "--sarif", "run.sarif",
                    "--baseline", "baseline.json", "--update-baseline", "--fail-on", "any"
                },
                out ComplianceCommand? command,
                out string? error);

            Assert.True(parsed, error);
            Assert.NotNull(command);
            Assert.Equal(ComplianceFramework.Iso27001, command!.Framework);
            Assert.Equal("/repo", command.Path);
            Assert.Equal("run.json", command.JsonPath);
            Assert.Equal("run.sarif", command.SarifPath);
            Assert.Equal("baseline.json", command.BaselinePath);
            Assert.True(command.UpdateBaseline);
            Assert.Equal(FailOn.Any, command.FailOn);
        }

        /// <summary>
        /// The parser refuses an unknown framework, a duplicate option, a missing framework and an update without a
        /// baseline path. Each is a usage error the action must not mistake for a clean audit.
        /// </summary>
        [Fact]
        public void TryParse_RejectsBadCommands()
        {
            Assert.False(ComplianceCommand.TryParse(
                new[] { "run", "--framework", "pci", "--path", "." }, out _, out _));
            Assert.False(ComplianceCommand.TryParse(
                new[] { "run", "--framework", "soc2", "--framework", "hipaa", "--path", "." }, out _, out _));
            Assert.False(ComplianceCommand.TryParse(
                new[] { "run", "--path", "." }, out _, out _));
            Assert.False(ComplianceCommand.TryParse(
                new[] { "run", "--framework", "soc2", "--path", ".", "--update-baseline" }, out _, out _));
            Assert.False(ComplianceCommand.TryParse(
                new[] { "audit", "--framework", "soc2" }, out _, out _));
        }

        /// <summary>
        /// The clean fixture exits 0 with every failure rule and writes the JSON and SARIF reports. This proves a
        /// clean service can pass the pull request gate and that both report formats are produced.
        /// </summary>
        [Fact]
        public void Run_CleanFixture_WritesReportsAndExitsZero()
        {
            using TempDirectory temp = new TempDirectory();
            string json = Path.Combine(temp.Path, "run.json");
            string sarif = Path.Combine(temp.Path, "run.sarif");
            StringWriter output = new StringWriter();

            int exitCode = ComplianceCli.Run(
                new[] { "run", "--framework", "soc2", "--path", Fixture("clean"), "--json", json, "--sarif", sarif, "--fail-on", "any" },
                output,
                new StringWriter());

            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(json));
            Assert.True(File.Exists(sarif));
            ComplianceRun run = ComplianceJson.Deserialize(File.ReadAllText(json));
            Assert.Equal(ComplianceFramework.Soc2, run.framework);
            Assert.Contains("2.1.0", File.ReadAllText(sarif));
            Assert.Contains("not a certification", output.ToString());
        }

        /// <summary>
        /// The gap fixture exits 1 with the default rule and names a failing control, so a pull request that introduces
        /// a gap cannot pass the gate silently.
        /// </summary>
        [Fact]
        public void Run_GapFixture_ExitsOneAndNamesTheFailure()
        {
            StringWriter output = new StringWriter();

            int exitCode = ComplianceCli.Run(
                new[] { "run", "--framework", "hipaa", "--path", Fixture("gaps") },
                output,
                new StringWriter());

            Assert.Equal(1, exitCode);
            Assert.Contains("HIPAA-164.312(a)(1)-ACCESS-CONTROL", output.ToString());
        }

        /// <summary>
        /// A baseline that already lists every failing control makes the same gap fixture exit 0 under the new-only
        /// rule, while a baseline without them still exits 1. This proves the gate needs a new failure, not the backlog.
        /// </summary>
        [Fact]
        public void Run_NewOnlyRule_ComparesAgainstTheBaseline()
        {
            using TempDirectory temp = new TempDirectory();
            string baseline = Path.Combine(temp.Path, "baseline.json");
            File.WriteAllText(
                baseline,
                JsonSerializer.Serialize(new
                {
                    failingControls = new[]
                    {
                        "SOC2-CC6-ACCESS-CONTROL", "SOC2-CC6-SECRETS", "SOC2-CC6-ENCRYPTION-AT-REST",
                        "SOC2-CC6-ENCRYPTION-IN-TRANSIT", "SOC2-CC7-AUDIT-LOGGING", "SOC2-C1-DATA-INVENTORY",
                        "SOC2-P4-RETENTION", "SOC2-CC7-DEPENDENCY-VULNERABILITIES"
                    }
                }));

            int known = ComplianceCli.Run(
                new[] { "run", "--framework", "soc2", "--path", Fixture("gaps"), "--baseline", baseline, "--fail-on", "new" },
                new StringWriter(),
                new StringWriter());

            File.WriteAllText(baseline, "{\"failingControls\":[]}");
            int unknown = ComplianceCli.Run(
                new[] { "run", "--framework", "soc2", "--path", Fixture("gaps"), "--baseline", baseline, "--fail-on", "new" },
                new StringWriter(),
                new StringWriter());

            Assert.Equal(0, known);
            Assert.Equal(1, unknown);
        }

        /// <summary>
        /// Updating the baseline writes the failing ids and makes the next run pass under the new-only rule. This is
        /// how a repository accepts its existing backlog once and then gates only on regressions.
        /// </summary>
        [Fact]
        public void Run_UpdateBaseline_AcceptsTheNextRun()
        {
            using TempDirectory temp = new TempDirectory();
            string baseline = Path.Combine(temp.Path, "baseline.json");

            int updated = ComplianceCli.Run(
                new[] { "run", "--framework", "soc2", "--path", Fixture("gaps"), "--baseline", baseline, "--update-baseline" },
                new StringWriter(),
                new StringWriter());

            Assert.Equal(0, updated);
            Assert.True(File.Exists(baseline));
            Assert.Contains("SOC2-CC6-ACCESS-CONTROL", File.ReadAllText(baseline));

            int next = ComplianceCli.Run(
                new[] { "run", "--framework", "soc2", "--path", Fixture("gaps"), "--baseline", baseline, "--fail-on", "new" },
                new StringWriter(),
                new StringWriter());

            Assert.Equal(0, next);
        }

        /// <summary>
        /// Help exits 0, and a usage error exits 2 with a message. This proves the action can tell a bad command from a
        /// real finding.
        /// </summary>
        [Fact]
        public void Run_HelpAndUsageErrors_HaveDistinctExitCodes()
        {
            Assert.Equal(0, ComplianceCli.Run(new[] { "--help" }, new StringWriter(), new StringWriter()));

            StringWriter error = new StringWriter();
            Assert.Equal(2, ComplianceCli.Run(
                new[] { "run", "--framework", "pci", "--path", "." },
                new StringWriter(),
                error));
            Assert.Contains("soc2", error.ToString());
        }

        /// <summary>
        /// The path of a fixture directory under the test output.
        /// </summary>
        /// <param name="name">The fixture name.</param>
        /// <returns>The full path.</returns>
        private static string Fixture(string name)
        {
            return Path.Combine(AppContext.BaseDirectory, "Fixtures", "frameworks", name);
        }

        /// <summary>
        /// A throwaway directory, removed when the test finishes.
        /// </summary>
        private sealed class TempDirectory : IDisposable
        {
            /// <summary>
            /// Creates the directory.
            /// </summary>
            public TempDirectory()
            {
                Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "aa-cli-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Path);
            }

            /// <summary>
            /// The directory path.
            /// </summary>
            public string Path { get; }

            /// <summary>
            /// Removes the directory.
            /// </summary>
            public void Dispose()
            {
                if (Directory.Exists(Path))
                {
                    Directory.Delete(Path, true);
                }
            }
        }
    }
}
