// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Xunit;

namespace AnointedAutomation.Analyzers.Cli.Tests
{
    /// <summary>
    /// Covers the gate reports: the JSON file holds the findings in the shape the existing output has, and the
    /// SARIF file is a SARIF 2.1.0 log with one result per finding.
    /// </summary>
    public class GateReportTests
    {
        /// <summary>
        /// Proves the JSON report of a gate finding holds the same fields as the analyzer output.
        /// </summary>
        [Fact]
        public void JsonReport_WritesGateFindingsInTheExistingShape()
        {
            List<Finding> findings = new List<Finding>();
            findings.Add(new Finding
            {
                RuleId = "C1",
                Path = "src/Widget.cs",
                line = 4,
                column = 9,
                Message = "Branch coverage 70% is below the 80% floor.",
                severity = DiagnosticSeverity.Warning
            });

            string json = JsonReport.Write(findings);

            using (JsonDocument document = JsonDocument.Parse(json))
            {
                Assert.Equal(1, document.RootElement.GetArrayLength());
                JsonElement first = document.RootElement[0];
                Assert.Equal("C1", first.GetProperty("ruleId").GetString());
                Assert.Equal("warning", first.GetProperty("severity").GetString());
                Assert.Equal("src/Widget.cs", first.GetProperty("path").GetString());
                Assert.Equal(4, first.GetProperty("line").GetInt32());
                Assert.Equal(9, first.GetProperty("column").GetInt32());
                Assert.Contains("below the 80% floor", first.GetProperty("message").GetString());
            }
        }

        /// <summary>
        /// Proves the SARIF report of a gate finding is a SARIF 2.1.0 log with one result per finding.
        /// </summary>
        [Fact]
        public void SarifReport_WritesGateFindingsInSarifTwoOneZero()
        {
            List<Finding> findings = new List<Finding>();
            findings.Add(new Finding
            {
                RuleId = "C1",
                Path = "src/Widget.cs",
                line = 4,
                column = 9,
                Message = "Branch coverage 70% is below the 80% floor.",
                severity = DiagnosticSeverity.Warning
            });

            string sarif = SarifReport.Write(findings, new List<DiagnosticDescriptor>(), "1.0.0");

            using (JsonDocument document = JsonDocument.Parse(sarif))
            {
                Assert.Equal("2.1.0", document.RootElement.GetProperty("version").GetString());
                JsonElement run = document.RootElement.GetProperty("runs")[0];
                Assert.Equal(1, run.GetProperty("results").GetArrayLength());
                JsonElement result = run.GetProperty("results")[0];
                Assert.Equal("C1", result.GetProperty("ruleId").GetString());
                Assert.Equal("warning", result.GetProperty("level").GetString());
                Assert.Equal(
                    "src/Widget.cs",
                    result.GetProperty("locations")[0].GetProperty("physicalLocation").GetProperty("artifactLocation").GetProperty("uri").GetString());
            }
        }
    }
}
