// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Tests for <see cref="SarifExport"/>: the log shape, rule distinctness, level mapping and skipped findings.
    /// </summary>
    public class SarifExportTests
    {
        [Fact]
        /// <summary>
        /// Verifies that a null run throws.
        /// </summary>
        public void ToSarif_NullRun_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => SarifExport.ToSarif(null!));
        }

        [Fact]
        /// <summary>
        /// Verifies the driver, the results in order, the level mapping, the uris and the region of a two control run.
        /// </summary>
        public void ToSarif_TwoControls_WritesEveryResult()
        {
            ComplianceRun run = new ComplianceRun
            {
                Id = "run-1",
                framework = ComplianceFramework.Soc2,
                startedAt = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero),
                finishedAt = new DateTimeOffset(2026, 1, 2, 3, 9, 5, TimeSpan.Zero),
                RootPath = @"C:\repo",
                ToolVersion = "1.2.3"
            };

            run.Controls.Add(new ControlResult
            {
                ControlId = "CC6.1",
                Title = "Logical access",
                status = ControlStatus.Fail,
                Findings = new List<Finding>
                {
                    new Finding
                    {
                        RuleId = "rule-high",
                        Message = "A secret is committed.",
                        FilePath = @"C:\repo\src\app.cs",
                        line = 42,
                        severity = FindingSeverity.High,
                        Remediation = "Rotate the secret."
                    },
                    new Finding
                    {
                        RuleId = "rule-low",
                        Message = "A comment is stale.",
                        FilePath = string.Empty,
                        line = 0,
                        severity = FindingSeverity.Low,
                        Remediation = string.Empty
                    }
                }
            });

            run.Controls.Add(new ControlResult
            {
                ControlId = "CC7.2",
                Title = "Monitoring",
                status = ControlStatus.Fail,
                Findings = new List<Finding>
                {
                    new Finding
                    {
                        RuleId = "rule-critical",
                        Message = "No alerting policy exists.",
                        FilePath = @"C:\repo\docs\policy.md",
                        line = 7,
                        severity = FindingSeverity.Critical,
                        Remediation = "Write the policy."
                    }
                }
            });

            JObject log = JObject.Parse(SarifExport.ToSarif(run));

            Assert.Equal("2.1.0", (string?)log["version"]);
            Assert.Equal("https://json.schemastore.org/sarif-2.1.0.json", (string?)log["$schema"]);
            Assert.Single((JArray)log["runs"]!);

            JObject tool = (JObject)log["runs"]![0]!["tool"]!;
            JObject driver = (JObject)tool["driver"]!;
            Assert.Equal("AnointedAutomation.Compliance", (string?)driver["name"]);
            Assert.Equal("1.2.3", (string?)driver["version"]);
            Assert.Equal("https://github.com/AnointedAutomation/AnointedAutomation", (string?)driver["informationUri"]);

            JArray results = (JArray)log["runs"]![0]!["results"]!;
            Assert.Equal(3, results.Count);

            Assert.Equal("rule-high", (string?)results[0]!["ruleId"]);
            Assert.Equal("error", (string?)results[0]!["level"]);
            Assert.Equal("A secret is committed.", (string?)results[0]!["message"]!["text"]);
            Assert.Equal("CC6.1", (string?)results[0]!["properties"]!["controlId"]);
            Assert.Equal("Rotate the secret.", (string?)results[0]!["properties"]!["remediation"]);
            Assert.Equal("src/app.cs", (string?)results[0]!["locations"]![0]!["physicalLocation"]!["artifactLocation"]!["uri"]);
            Assert.Equal(42, (int)results[0]!["locations"]![0]!["physicalLocation"]!["region"]!["startLine"]!);

            Assert.Equal("rule-low", (string?)results[1]!["ruleId"]);
            Assert.Equal("note", (string?)results[1]!["level"]);
            Assert.Null(results[1]!["locations"]);
            Assert.Equal(string.Empty, (string?)results[1]!["properties"]!["remediation"]);

            Assert.Equal("rule-critical", (string?)results[2]!["ruleId"]);
            Assert.Equal("error", (string?)results[2]!["level"]);
            Assert.Equal("docs/policy.md", (string?)results[2]!["locations"]![0]!["physicalLocation"]!["artifactLocation"]!["uri"]);
            Assert.Equal(7, (int)results[2]!["locations"]![0]!["physicalLocation"]!["region"]!["startLine"]!);
        }

        [Fact]
        /// <summary>
        /// Verifies that a shared rule id yields one rule, in first seen order, described by its first finding.
        /// </summary>
        public void ToSarif_SharedRuleId_WritesOneRuleInFirstSeenOrder()
        {
            ComplianceRun run = new ComplianceRun
            {
                Id = "run-2",
                framework = ComplianceFramework.Iso27001,
                startedAt = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero),
                finishedAt = new DateTimeOffset(2026, 1, 2, 3, 4, 6, TimeSpan.Zero),
                ToolVersion = "1.2.3"
            };

            run.Controls.Add(new ControlResult
            {
                ControlId = "A.5.1",
                Title = "Policies",
                status = ControlStatus.Fail,
                Findings = new List<Finding>
                {
                    new Finding { RuleId = "shared", Message = "First message.", severity = FindingSeverity.Medium },
                    new Finding { RuleId = "other", Message = "Other message.", severity = FindingSeverity.Medium },
                    new Finding { RuleId = "shared", Message = "Second message.", severity = FindingSeverity.Medium }
                }
            });

            JObject log = JObject.Parse(SarifExport.ToSarif(run));
            JArray rules = (JArray)log["runs"]![0]!["tool"]!["driver"]!["rules"]!;

            Assert.Equal(2, rules.Count);
            Assert.Equal("shared", (string?)rules[0]!["id"]);
            Assert.Equal("shared", (string?)rules[0]!["name"]);
            Assert.Equal("First message.", (string?)rules[0]!["shortDescription"]!["text"]);
            Assert.Equal("other", (string?)rules[1]!["id"]);
            Assert.Equal("Other message.", (string?)rules[1]!["shortDescription"]!["text"]);

            JArray results = (JArray)log["runs"]![0]!["results"]!;
            Assert.Equal(3, results.Count);
            Assert.Equal("warning", (string?)results[0]!["level"]);
            Assert.Equal("warning", (string?)results[1]!["level"]);
            Assert.Equal("warning", (string?)results[2]!["level"]);
        }

        [Fact]
        /// <summary>
        /// Verifies that a finding with no rule id is left out of the results and the rules.
        /// </summary>
        public void ToSarif_EmptyRuleId_SkipsFinding()
        {
            ComplianceRun run = new ComplianceRun
            {
                Id = "run-3",
                framework = ComplianceFramework.Gdpr,
                startedAt = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero),
                finishedAt = new DateTimeOffset(2026, 1, 2, 3, 4, 6, TimeSpan.Zero),
                ToolVersion = "1.2.3"
            };

            run.Controls.Add(new ControlResult
            {
                ControlId = "Art.32",
                Title = "Security of processing",
                status = ControlStatus.Fail,
                Findings = new List<Finding>
                {
                    new Finding { RuleId = string.Empty, Message = "Nameless.", severity = FindingSeverity.High },
                    new Finding { RuleId = "kept", Message = "Named.", severity = FindingSeverity.High }
                }
            });

            JObject log = JObject.Parse(SarifExport.ToSarif(run));
            JArray rules = (JArray)log["runs"]![0]!["tool"]!["driver"]!["rules"]!;
            JArray results = (JArray)log["runs"]![0]!["results"]!;

            Assert.Single(rules);
            Assert.Equal("kept", (string?)rules[0]!["id"]);
            Assert.Single(results);
            Assert.Equal("kept", (string?)results[0]!["ruleId"]);
        }

        [Fact]
        /// <summary>
        /// Verifies that an empty tool version is reported as 0.0.0.
        /// </summary>
        public void ToSarif_EmptyToolVersion_WritesFallbackVersion()
        {
            ComplianceRun run = new ComplianceRun
            {
                Id = "run-4",
                framework = ComplianceFramework.Hipaa,
                startedAt = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero),
                finishedAt = new DateTimeOffset(2026, 1, 2, 3, 4, 6, TimeSpan.Zero),
                ToolVersion = string.Empty
            };

            run.Controls.Add(new ControlResult
            {
                ControlId = "164.312",
                Title = "Access control",
                status = ControlStatus.Fail,
                Findings = new List<Finding>
                {
                    new Finding { RuleId = "rule-1", Message = "Issue.", severity = FindingSeverity.Low }
                }
            });

            JObject log = JObject.Parse(SarifExport.ToSarif(run));

            Assert.Equal("0.0.0", (string?)log["runs"]![0]!["tool"]!["driver"]!["version"]);
        }
    }
}
