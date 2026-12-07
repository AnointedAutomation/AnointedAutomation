// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Tests for <see cref="SarifExport"/>: the log shape, rule distinctness, level mapping, uris and rejecting a
    /// finding that has no rule id.
    /// </summary>
    public class SarifExportTests
    {
        [Fact]
        /// <summary>
        /// Verifies that a null run throws.
        /// </summary>
        public void ToSarif_NullRun_Throws()
        {
            // The null is intentional: it exercises the ArgumentNullException guard.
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

            Assert.Equal("2.1.0", (string?)Req(log, "version"));
            Assert.Equal("https://json.schemastore.org/sarif-2.1.0.json", (string?)Req(log, "['$schema']"));
            Assert.Single((JArray)Req(log, "runs"));

            Assert.Equal("AnointedAutomation.Compliance", (string?)Req(log, "runs[0].tool.driver.name"));
            Assert.Equal("1.2.3", (string?)Req(log, "runs[0].tool.driver.version"));
            Assert.Equal("https://github.com/AnointedAutomation/AnointedAutomation", (string?)Req(log, "runs[0].tool.driver.informationUri"));

            Assert.Equal(3, ((JArray)Req(log, "runs[0].results")).Count);

            Assert.Equal("rule-high", (string?)Req(log, "runs[0].results[0].ruleId"));
            Assert.Equal("error", (string?)Req(log, "runs[0].results[0].level"));
            Assert.Equal("A secret is committed.", (string?)Req(log, "runs[0].results[0].message.text"));
            Assert.Equal("CC6.1", (string?)Req(log, "runs[0].results[0].properties.controlId"));
            Assert.Equal("Rotate the secret.", (string?)Req(log, "runs[0].results[0].properties.remediation"));
            Assert.Equal("src/app.cs", (string?)Req(log, "runs[0].results[0].locations[0].physicalLocation.artifactLocation.uri"));
            Assert.Equal(42, (int)Req(log, "runs[0].results[0].locations[0].physicalLocation.region.startLine"));

            Assert.Equal("rule-low", (string?)Req(log, "runs[0].results[1].ruleId"));
            Assert.Equal("note", (string?)Req(log, "runs[0].results[1].level"));
            Assert.Null(log.SelectToken("runs[0].results[1].locations"));
            Assert.Equal(string.Empty, (string?)Req(log, "runs[0].results[1].properties.remediation"));

            Assert.Equal("rule-critical", (string?)Req(log, "runs[0].results[2].ruleId"));
            Assert.Equal("error", (string?)Req(log, "runs[0].results[2].level"));
            Assert.Equal("docs/policy.md", (string?)Req(log, "runs[0].results[2].locations[0].physicalLocation.artifactLocation.uri"));
            Assert.Equal(7, (int)Req(log, "runs[0].results[2].locations[0].physicalLocation.region.startLine"));
        }

        [Fact]
        /// <summary>
        /// Verifies that a shared rule id yields one rule, in first seen order, described by its rule id.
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

            Assert.Equal(2, ((JArray)Req(log, "runs[0].tool.driver.rules")).Count);
            Assert.Equal("shared", (string?)Req(log, "runs[0].tool.driver.rules[0].id"));
            Assert.Equal("shared", (string?)Req(log, "runs[0].tool.driver.rules[0].name"));
            Assert.Equal("shared", (string?)Req(log, "runs[0].tool.driver.rules[0].shortDescription.text"));
            Assert.Equal("other", (string?)Req(log, "runs[0].tool.driver.rules[1].id"));
            Assert.Equal("other", (string?)Req(log, "runs[0].tool.driver.rules[1].shortDescription.text"));

            Assert.Equal(3, ((JArray)Req(log, "runs[0].results")).Count);
            Assert.Equal("warning", (string?)Req(log, "runs[0].results[0].level"));
            Assert.Equal("warning", (string?)Req(log, "runs[0].results[1].level"));
            Assert.Equal("warning", (string?)Req(log, "runs[0].results[2].level"));
        }

        [Fact]
        /// <summary>
        /// Verifies that the run validation rejects a finding with no rule id before anything is written.
        /// </summary>
        public void ToSarif_EmptyRuleId_IsRejectedByValidation()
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

            // ToSarif validates the run first, so the model invariant (Finding.Validate) rejects the empty rule id.
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => SarifExport.ToSarif(run));

            Assert.Equal("A finding has no rule id.", exception.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that an empty tool version leaves the driver version out of the log.
        /// </summary>
        public void ToSarif_EmptyToolVersion_OmitsVersion()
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

            Assert.Equal("AnointedAutomation.Compliance", (string?)Req(log, "runs[0].tool.driver.name"));
            Assert.Null(log.SelectToken("runs[0].tool.driver.version"));
        }

        [Fact]
        /// <summary>
        /// Verifies that an unknown severity is rejected by validation before any mapping.
        /// </summary>
        public void ToSarif_UnknownSeverity_IsRejected()
        {
            ComplianceRun run = new ComplianceRun
            {
                Id = "run-5",
                framework = ComplianceFramework.Soc2,
                startedAt = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero),
                finishedAt = new DateTimeOffset(2026, 1, 2, 3, 4, 6, TimeSpan.Zero),
                ToolVersion = "1.2.3"
            };

            run.Controls.Add(new ControlResult
            {
                ControlId = "CC6.1",
                Title = "Logical access",
                status = ControlStatus.Fail,
                Findings = new List<Finding>
                {
                    new Finding { RuleId = "rule-unknown", Message = "Unrated.", severity = FindingSeverity.Unknown }
                }
            });

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => SarifExport.ToSarif(run));

            Assert.Equal("Finding rule-unknown has no severity.", exception.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that a severity outside the enum stops the export, naming the rule that produced the finding.
        /// </summary>
        public void ToSarif_UndefinedSeverity_ThrowsNamingTheRule()
        {
            ComplianceRun run = new ComplianceRun
            {
                Id = "run-8",
                framework = ComplianceFramework.Soc2,
                startedAt = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero),
                finishedAt = new DateTimeOffset(2026, 1, 2, 3, 4, 6, TimeSpan.Zero),
                ToolVersion = "1.2.3"
            };

            run.Controls.Add(new ControlResult
            {
                ControlId = "CC6.1",
                Title = "Logical access",
                status = ControlStatus.Fail,
                Findings = new List<Finding>
                {
                    new Finding { RuleId = "rule-undefined", Message = "Unrated.", line = 0, severity = (FindingSeverity)9 }
                }
            });

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => SarifExport.ToSarif(run));

            Assert.Equal("Finding rule-undefined has an undefined severity 9.", exception.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that a path outside the run root keeps its full normalised path in the uri.
        /// </summary>
        public void ToSarif_PathOutsideRoot_KeepsFullUri()
        {
            ComplianceRun run = new ComplianceRun
            {
                Id = "run-6",
                framework = ComplianceFramework.Soc2,
                startedAt = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero),
                finishedAt = new DateTimeOffset(2026, 1, 2, 3, 4, 6, TimeSpan.Zero),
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
                    new Finding { RuleId = "rule-1", Message = "Issue.", FilePath = @"D:\elsewhere\file.cs", severity = FindingSeverity.High }
                }
            });

            JObject log = JObject.Parse(SarifExport.ToSarif(run));

            Assert.Equal("D:/elsewhere/file.cs", (string?)Req(log, "runs[0].results[0].locations[0].physicalLocation.artifactLocation.uri"));
        }

        [Fact]
        /// <summary>
        /// Verifies that an empty run root reports the finding path with forward slashes and nothing stripped.
        /// </summary>
        public void ToSarif_EmptyRootPath_ReportsTheFilePath()
        {
            ComplianceRun run = new ComplianceRun
            {
                Id = "run-7",
                framework = ComplianceFramework.Soc2,
                startedAt = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero),
                finishedAt = new DateTimeOffset(2026, 1, 2, 3, 4, 6, TimeSpan.Zero),
                RootPath = string.Empty,
                ToolVersion = "1.2.3"
            };

            run.Controls.Add(new ControlResult
            {
                ControlId = "CC6.1",
                Title = "Logical access",
                status = ControlStatus.Fail,
                Findings = new List<Finding>
                {
                    new Finding { RuleId = "rule-1", Message = "Issue.", FilePath = @"src\app.cs", severity = FindingSeverity.High }
                }
            });

            JObject log = JObject.Parse(SarifExport.ToSarif(run));

            Assert.Equal("src/app.cs", (string?)Req(log, "runs[0].results[0].locations[0].physicalLocation.artifactLocation.uri"));
        }

        /// <summary>
        /// Reads a required token by path, failing the test when the path is missing.
        /// </summary>
        /// <param name="token">The token to search.</param>
        /// <param name="path">The token path, such as <c>runs[0].results[0].level</c>.</param>
        /// <returns>The token at the path.</returns>
        private static JToken Req(JToken token, string path)
        {
            JToken? found = token.SelectToken(path);
            Assert.NotNull(found);
            return found;
        }
    }
}
