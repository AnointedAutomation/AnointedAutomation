// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using AnointedAutomation.Compliance;
using AnointedAutomation.Compliance.Cli;
using AnointedAutomation.Logging;
using Newtonsoft.Json.Linq;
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
        /// A baseline that lists no failing controls is refused instead of read as an empty backlog, for both a missing
        /// member and an explicit null. Treating it as empty would turn a hand-written or truncated baseline into a gate
        /// that reports every existing gap as new.
        /// </summary>
        [Fact]
        public void Load_BaselineWithoutFailingControls_Throws()
        {
            using TempDirectory temp = new TempDirectory();
            string missing = Path.Combine(temp.Path, "missing.json");
            File.WriteAllText(missing, "{\"framework\":\"soc2\"}");

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceBaseline.Load(missing));

            Assert.Contains(missing, exception.Message);
            Assert.Contains("FailingControls", exception.Message);

            string nullList = Path.Combine(temp.Path, "null.json");
            File.WriteAllText(nullList, "{\"failingControls\":null}");
            Assert.Throws<InvalidOperationException>(() => ComplianceBaseline.Load(nullList));
        }

        /// <summary>
        /// The same baseline passed on the command line exits 2 and logs the full exception through LogMessage, with the
        /// baseline path, so an operator can see what the run refused and where to look instead of only one line of text.
        /// </summary>
        [Fact]
        public void Run_BaselineWithoutFailingControls_LogsTheFullExceptionAndExitsTwo()
        {
            using TempDirectory temp = new TempDirectory();
            string baseline = Path.Combine(temp.Path, "baseline.json");
            File.WriteAllText(baseline, "{\"framework\":\"soc2\"}");
            string prefix = "ComplianceCli.Run: the baseline '" + baseline + "' could not be read.";

            List<LogMessage> errors = new List<LogMessage>();
            LogMessage.LogAddedEventHandler handler = CaptureErrors(errors, prefix);
            LogMessage.LogAdded += handler;
            int exitCode;
            try
            {
                exitCode = ComplianceCli.Run(
                    new[] { "run", "--framework", "soc2", "--path", Fixture("clean"), "--baseline", baseline, "--fail-on", "new" },
                    new StringWriter(),
                    new StringWriter());
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }

            Assert.Equal(2, exitCode);
            LogMessage logged = Assert.Single(errors);
            Assert.NotNull(logged.Message);
            Assert.Contains("InvalidOperationException", logged.Message, StringComparison.Ordinal);
            Assert.Contains("Baseline has no FailingControls", logged.Message, StringComparison.Ordinal);
            Assert.Equal(typeof(InvalidOperationException).FullName, logged.ExceptionType);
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
        /// An ISO/IEC 27001 run writes the Statement of Applicability draft to the requested file, with the draft warning
        /// and every control, so the person who owns the ISMS receives the statement they must review.
        /// </summary>
        [Fact]
        public void Run_Iso27001WithSoa_WritesTheStatementOfApplicabilityDraft()
        {
            using TempDirectory temp = new TempDirectory();
            string soa = Path.Combine(temp.Path, "soa.md");

            int exitCode = ComplianceCli.Run(
                new[] { "run", "--framework", "iso27001", "--path", Fixture("clean"), "--soa", soa, "--fail-on", "any" },
                new StringWriter(),
                new StringWriter());

            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(soa));
            string text = File.ReadAllText(soa);
            Assert.Contains("# Statement of Applicability (draft)", text);
            Assert.Contains("ISO27001-A.8.32-CHANGE-MANAGEMENT", text);
            Assert.Contains("not a certification", text);
        }

        /// <summary>
        /// A named baseline that does not exist is a usage error that is logged, never an empty backlog, so a typo in
        /// the path cannot turn every failing control into a new one.
        /// </summary>
        [Fact]
        public void Run_MissingBaseline_LogsAndExitsTwo()
        {
            using TempDirectory temp = new TempDirectory();
            string baseline = Path.Combine(temp.Path, "typo.json");
            string expected = "ComplianceCli.Run: the baseline '" + baseline + "' does not exist.";

            List<LogMessage> warnings = new List<LogMessage>();
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                if (e.Log.messageType == MessageType.Warning && e.Log.Message != null
                    && e.Log.Message.StartsWith(expected, StringComparison.Ordinal))
                {
                    lock (warnings)
                    {
                        warnings.Add(e.Log);
                    }
                }
            };
            LogMessage.LogAdded += handler;
            StringWriter error = new StringWriter();
            int exitCode;
            try
            {
                exitCode = ComplianceCli.Run(
                    new[] { "run", "--framework", "soc2", "--path", Fixture("clean"), "--baseline", baseline, "--fail-on", "new" },
                    new StringWriter(),
                    error);
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }

            Assert.Equal(2, exitCode);
            Assert.Single(warnings);
            Assert.Contains("does not exist", error.ToString(), StringComparison.Ordinal);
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
                        "SOC2-CC6-ENCRYPTION-IN-TRANSIT", "SOC2-CC6-LEAST-PRIVILEGE", "SOC2-CC7-AUDIT-LOGGING",
                        "SOC2-CC7-ERROR-LOGGING", "SOC2-CC7-ALERTING", "SOC2-CC8-CI", "SOC2-CC8-CODE-REVIEW",
                        "SOC2-A1-HEALTH-CHECKS", "SOC2-C1-DATA-INVENTORY", "SOC2-C1-KEY-ROTATION",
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
        /// A report path that cannot be written exits 2 and logs the full exception with the paths, instead of throwing
        /// an unlogged stack trace.
        /// </summary>
        [Fact]
        public void Run_UnwritableReportPath_LogsTheExceptionAndExitsTwo()
        {
            using TempDirectory temp = new TempDirectory();
            string blocker = Path.Combine(temp.Path, "blocker");
            File.WriteAllText(blocker, "a file where a directory is needed");
            string json = Path.Combine(blocker, "run.json");
            string prefix = "ComplianceCli.Run: a report or baseline file";

            List<LogMessage> errors = new List<LogMessage>();
            LogMessage.LogAddedEventHandler handler = CaptureErrors(errors, prefix);
            LogMessage.LogAdded += handler;
            int exitCode;
            try
            {
                exitCode = ComplianceCli.Run(
                    new[] { "run", "--framework", "soc2", "--path", Fixture("clean"), "--json", json, "--fail-on", "none" },
                    new StringWriter(),
                    new StringWriter());
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }

            Assert.Equal(2, exitCode);
            LogMessage logged = Assert.Single(errors);
            Assert.NotNull(logged.Message);
            Assert.Contains(json, logged.Message, StringComparison.Ordinal);
            Assert.NotNull(logged.ExceptionType);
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
        /// The <c>--contract</c> option writes a versioned audit contract with exactly the result and the finding
        /// pages, pages every finding once in order, and no source text or secret from the checkout.
        /// </summary>
        [Fact]
        public void Run_WithContract_WritesTheVersionedContract()
        {
            using TempDirectory temp = new TempDirectory();
            string marker = "EVIDENCE_MARKER_" + Guid.NewGuid().ToString("N");
            string secret = "sk" + "_live_" + "51HxQyZ8kTq3vR7mN2pL9wB4c";
            Directory.CreateDirectory(Path.Combine(temp.Path, "src"));
            File.WriteAllText(Path.Combine(temp.Path, "src", "Payments.cs"),
                "// " + marker + "\npublic class Payments { private const string ApiKey = \"" + secret + "\"; }");
            File.WriteAllText(Path.Combine(temp.Path, "appsettings.json"), "{ \"Stripe\": { \"SecretKey\": \"" + secret + "\" } }");
            string contract = Path.Combine(temp.Path, "contract.json");

            int exitCode = ComplianceCli.Run(
                new[] { "run", "--framework", "soc2", "--path", temp.Path, "--contract", contract, "--fail-on", "none" },
                new StringWriter(),
                new StringWriter());

            Assert.Equal(0, exitCode);
            string text = File.ReadAllText(contract);
            Assert.DoesNotContain(marker, text, StringComparison.Ordinal);
            Assert.DoesNotContain(secret, text, StringComparison.Ordinal);

            JObject document = JObject.Parse(text);
            Assert.Equal(2, document.Count);
            Assert.True(document.ContainsKey("Result"));
            Assert.True(document.ContainsKey("FindingPages"));

            AuditResult result = AuditContract.DeserializeResult(document["Result"]!.ToString());
            Assert.Equal(AuditContract.Version, result.ContractVersion);
            Assert.Equal(ComplianceFramework.Soc2, result.framework);

            JArray pages = Assert.IsType<JArray>(document["FindingPages"]);
            Assert.NotEmpty(pages);

            List<string> keys = new List<string>();
            int total = -1;
            int offset = 0;
            foreach (JToken pageToken in pages)
            {
                AuditFindingPage page = AuditContract.DeserializePage(pageToken.ToString());
                if (total < 0)
                {
                    total = page.total;
                }

                Assert.Equal(total, page.total);
                Assert.Equal(offset, page.offset);
                foreach (AuditFinding finding in page.Items)
                {
                    keys.Add(finding.ControlId + "|" + finding.RuleId + "|" + finding.FilePath + "|" + finding.line + "|" + finding.Message);
                }
                offset += page.Items.Count;
            }

            Assert.NotEmpty(keys);
            Assert.Equal(total, keys.Count);
            Assert.Equal(keys.Count, new HashSet<string>(keys, StringComparer.Ordinal).Count);
        }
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
            ComplianceCommand parsedCommand = Assert.IsType<ComplianceCommand>(command);
            Assert.Equal(ComplianceFramework.Iso27001, parsedCommand.Framework);
            Assert.Equal("/repo", command.Path);
            Assert.Equal("run.json", command.JsonPath);
            Assert.Equal("run.sarif", command.SarifPath);
            Assert.Equal("baseline.json", command.BaselinePath);
            Assert.True(command.UpdateBaseline);
            Assert.Equal(FailOn.Any, command.FailOn);
        }

        /// <summary>
        /// The Statement of Applicability option parses for an ISO/IEC 27001 run and is refused for another framework,
        /// because a Statement of Applicability is an ISO/IEC 27001 document and the CLI must not write one for SOC 2.
        /// </summary>
        [Fact]
        public void TryParse_AcceptsSoaForIsoAndRejectsItForAnotherFramework()
        {
            Assert.True(ComplianceCommand.TryParse(
                new[] { "run", "--framework", "iso27001", "--path", ".", "--soa", "soa.md" },
                out ComplianceCommand? command,
                out string? error), error);
            Assert.Equal("soa.md", Assert.IsType<ComplianceCommand>(command).SoaPath);

            Assert.False(ComplianceCommand.TryParse(
                new[] { "run", "--framework", "soc2", "--path", ".", "--soa", "soa.md" },
                out _,
                out string? usageError));
            Assert.Contains("--framework iso27001", usageError);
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

        private static LogMessage.LogAddedEventHandler CaptureErrors(List<LogMessage> errors, string prefix)
        {
            return (sender, e) =>
            {
                if (e.Log.messageType == MessageType.Error && e.Log.Message != null
                    && e.Log.Message.StartsWith(prefix, StringComparison.Ordinal))
                {
                    lock (errors)
                    {
                        errors.Add(e.Log);
                    }
                }
            };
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
