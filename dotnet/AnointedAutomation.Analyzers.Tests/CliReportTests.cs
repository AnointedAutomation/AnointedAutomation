// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using AnointedAutomation.Analyzers.Cli;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Unit tests for the CLI report and baseline files: JSON, SARIF 2.1.0 and baseline round trips, including the
    /// failure messages for a malformed or incomplete baseline.
    /// </summary>
    public class CliReportTests
    {
        /// <summary>
        /// Creates one sample finding.
        /// </summary>
        /// <returns>The finding.</returns>
        private static Finding SampleFinding()
        {
            return new Finding
            {
                RuleId = "AA0002",
                Severity = "warning",
                Path = "src/Sample.cs",
                Line = 12,
                Column = 5,
                Message = "Use string.Equals with a StringComparison."
            };
        }

        /// <summary>
        /// Proves that WriteJson writes a JSON array with camelCase keys and creates the report directory.
        /// </summary>
        [Fact]
        public void WriteJson_WritesCamelCaseArray()
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string reportPath = System.IO.Path.Combine(directory.Path, "reports", "findings.json");

            AnalyzeReportWriter.WriteJson(reportPath, new List<Finding> { SampleFinding() });

            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(reportPath));
            JsonElement root = document.RootElement;
            Assert.Equal(JsonValueKind.Array, root.ValueKind);
            JsonElement finding = Assert.Single(root.EnumerateArray().ToArray());
            Assert.Equal("AA0002", finding.GetProperty("ruleId").GetString());
            Assert.Equal("warning", finding.GetProperty("severity").GetString());
            Assert.Equal("src/Sample.cs", finding.GetProperty("path").GetString());
            Assert.Equal(12, finding.GetProperty("line").GetInt32());
            Assert.Equal(5, finding.GetProperty("column").GetInt32());
            Assert.Equal("Use string.Equals with a StringComparison.", finding.GetProperty("message").GetString());
        }

        /// <summary>
        /// Proves that WriteJson and WriteSarif refuse a null path or finding list.
        /// </summary>
        [Fact]
        public void Reports_RejectNullArguments()
        {
            Assert.Throws<ArgumentNullException>(() => AnalyzeReportWriter.WriteJson(null!, new List<Finding>()));
            Assert.Throws<ArgumentNullException>(() => AnalyzeReportWriter.WriteJson("out.json", null!));
            Assert.Throws<ArgumentNullException>(() => AnalyzeReportWriter.WriteSarif(null!, new List<Finding>()));
            Assert.Throws<ArgumentNullException>(() => AnalyzeReportWriter.WriteSarif("out.sarif", null!));
        }

        /// <summary>
        /// Proves that WriteSarif writes SARIF 2.1.0 with one rule per distinct id and maps each severity to its level.
        /// </summary>
        [Fact]
        public void WriteSarif_WritesRulesAndMappedLevels()
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string reportPath = System.IO.Path.Combine(directory.Path, "findings.sarif");
            List<Finding> findings = new List<Finding>
            {
                new Finding { RuleId = "AA0001", Severity = "warning", Path = "a.cs", Line = 1, Column = 1, Message = "one" },
                new Finding { RuleId = "AA0001", Severity = "error", Path = "b.cs", Line = 2, Column = 3, Message = "two" },
                new Finding { RuleId = "AA0004", Severity = "info", Path = "c.cs", Line = 3, Column = 4, Message = "three" },
                new Finding { RuleId = "AA0006", Severity = "hidden", Path = "d.cs", Line = 4, Column = 5, Message = "four" }
            };

            AnalyzeReportWriter.WriteSarif(reportPath, findings);

            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(reportPath));
            JsonElement root = document.RootElement;
            Assert.Equal("2.1.0", root.GetProperty("version").GetString());
            Assert.Equal("https://json.schemastore.org/sarif-2.1.0.json", root.GetProperty("$schema").GetString());
            JsonElement run = Assert.Single(root.GetProperty("runs").EnumerateArray().ToArray());
            JsonElement driver = run.GetProperty("tool").GetProperty("driver");
            Assert.Equal("AnointedAutomation.Analyzers", driver.GetProperty("name").GetString());
            Assert.Equal("1.0.0", driver.GetProperty("version").GetString());
            Assert.Equal(3, driver.GetProperty("rules").GetArrayLength());
            JsonElement[] results = run.GetProperty("results").EnumerateArray().ToArray();
            Assert.Equal(4, results.Length);
            Assert.Equal("warning", results[0].GetProperty("level").GetString());
            Assert.Equal("error", results[1].GetProperty("level").GetString());
            Assert.Equal("note", results[2].GetProperty("level").GetString());
            Assert.Equal("none", results[3].GetProperty("level").GetString());
            Assert.Equal("AA0004", results[2].GetProperty("ruleId").GetString());
        }

        /// <summary>
        /// Proves that a baseline written by Write loads back, ignores line and column, and compares rule, path and
        /// message.
        /// </summary>
        [Fact]
        public void Baseline_RoundTripsAndIgnoresLineAndColumn()
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string baselinePath = System.IO.Path.Combine(directory.Path, "baselines", "baseline.json");

            AnalyzeBaseline.Write(baselinePath, new List<Finding> { SampleFinding() });
            AnalyzeBaseline baseline = AnalyzeBaseline.Load(baselinePath);

            Assert.Equal(AnalyzeCli.ToolVersion, baseline.ToolVersion);
            Assert.NotEqual(default(DateTimeOffset), baseline.GeneratedAt);
            BaselineFinding known = Assert.Single(baseline.Findings);
            Assert.Equal("AA0002", known.RuleId);
            Assert.Equal("src/Sample.cs", known.Path);
            Assert.Equal("Use string.Equals with a StringComparison.", known.Message);
            Assert.True(baseline.Contains(new Finding
            {
                RuleId = "AA0002",
                Severity = "warning",
                Path = "src/Sample.cs",
                Line = 99,
                Column = 1,
                Message = "Use string.Equals with a StringComparison."
            }));
            Assert.False(baseline.Contains(new Finding
            {
                RuleId = "AA0002",
                Severity = "warning",
                Path = "src/Other.cs",
                Line = 12,
                Column = 5,
                Message = "Use string.Equals with a StringComparison."
            }));
        }

        /// <summary>
        /// Proves that a malformed baseline fails with the path in the message and the JSON error as the inner error.
        /// </summary>
        [Fact]
        public void Baseline_InvalidJson_ThrowsWithPath()
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string baselinePath = directory.WriteFile("baseline.json", "not json");

            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => AnalyzeBaseline.Load(baselinePath));

            Assert.Contains(baselinePath, error.Message, StringComparison.Ordinal);
            Assert.Contains("is not valid JSON", error.Message, StringComparison.Ordinal);
            Assert.IsType<JsonException>(error.InnerException);
        }

        /// <summary>
        /// Proves that an empty baseline file and a baseline with a null findings list are refused.
        /// </summary>
        [Fact]
        public void Baseline_EmptyOrNullFindings_Throws()
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string emptyPath = directory.WriteFile("empty.json", "null");
            string nullFindingsPath = directory.WriteFile("null-findings.json", "{\"toolVersion\":\"1.0.0\",\"generatedAt\":\"2026-01-01T00:00:00+00:00\",\"findings\":null}");

            InvalidOperationException emptyError = Assert.Throws<InvalidOperationException>(() => AnalyzeBaseline.Load(emptyPath));
            InvalidOperationException nullFindingsError = Assert.Throws<InvalidOperationException>(() => AnalyzeBaseline.Load(nullFindingsPath));

            Assert.Contains("is empty", emptyError.Message, StringComparison.Ordinal);
            Assert.Contains("has no findings list", nullFindingsError.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves that Write and Load refuse null paths and a null finding list.
        /// </summary>
        [Fact]
        public void Baseline_RejectNullArguments()
        {
            Assert.Throws<ArgumentNullException>(() => AnalyzeBaseline.Load(null!));
            Assert.Throws<ArgumentNullException>(() => AnalyzeBaseline.Write(null!, new List<Finding>()));
            Assert.Throws<ArgumentNullException>(() => AnalyzeBaseline.Write("baseline.json", null!));
        }
    }
}
