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
        /// <summary>
        /// Handing the exporter no run at all is refused immediately with an argument error instead of producing an
        /// empty log. This matters because a caller that forgot to pass a run would otherwise upload a blank report and
        /// the security review would look clean when nothing had actually been checked.
        /// </summary>
        [Fact]
        public void ToSarif_NullRun_Throws()
        {
            // The null is intentional: it exercises the ArgumentNullException guard.
            Assert.Throws<ArgumentNullException>(() => SarifExport.ToSarif(NullArgument.Of<ComplianceRun>()));
        }

        /// <summary>
        /// A run with two failing controls and three findings (high, low and critical) must export the SARIF version and
        /// schema, a single run, the tool driver's name, version and information link, and then every finding in order
        /// with its rule id, message, control id and remediation. Findings that name a file must carry the forward slash
        /// uri plus starting line while the finding with no file path gets no locations block, and high and critical
        /// must come out as errors with low as a note. This is the whole upload contract: if any part of it drifted, code
        /// scanning would reject the log or pin the findings to the wrong place, so a committed secret at line 42 could
        /// go unreported or be blamed on a harmless line.
        /// </summary>
        [Fact]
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

        /// <summary>
        /// Three findings share two rule ids, appearing as the shared id, then a different one, then the shared id
        /// again. The log must define exactly two rules in the order they were first seen, each named and described by
        /// its rule id, while all three findings still appear as separate results. Repeating a rule per finding would
        /// bloat the report and shuffle its order between runs, which makes two scans of the same code hard to compare
        /// and hides whether anything actually changed.
        /// </summary>
        [Fact]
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

        /// <summary>
        /// A run whose first finding has a blank rule id is handed to the exporter alongside a second, properly named
        /// finding, and the export must refuse with the message that a finding has no rule id. This keeps an unlabelled
        /// finding out of the upload, where it could not be tied to a rule or tracked over time and would make the whole
        /// report invalid, so a genuine issue would vanish along with the log.
        /// </summary>
        [Fact]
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

        /// <summary>
        /// A run built without a version stamp exports a driver that names the tool and links to it but carries no
        /// version field at all, rather than an empty one. The SARIF schema would accept a blank version, but an empty
        /// string carries no information, so the driver leaves the field out instead of publishing a meaningless value.
        /// </summary>
        [Fact]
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

        /// <summary>
        /// A finding left at the "unknown" severity is rejected with the message that it has no severity, instead of
        /// being quietly mapped to some default level. This is the safeguard against an un-triaged finding being
        /// published as a harmless note, which would bury a real problem in the upload rather than forcing someone to
        /// grade it.
        /// </summary>
        [Fact]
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

        /// <summary>
        /// A finding carrying a severity number that the severity list does not define is refused by the validation
        /// that runs before anything is written, and the error names both the rule and the bad number. This catches
        /// corrupt or hand-edited data being exported under a level nobody chose, which would mislead the people
        /// triaging the report about how serious the issue really is.
        /// </summary>
        [Fact]
        public void ToSarif_UndefinedSeverity_RejectedByValidationNamingTheRule()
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

        /// <summary>
        /// A finding on a drive outside the repository root the run inspected cannot be made relative, so it is
        /// reported as a file URI of its full path. A bare <c>D:/...</c> path would be read as the scheme <c>D</c>,
        /// which is not a usable location and would leave a real problem outside the tree unopenable.
        /// </summary>
        [Fact]
        public void ToSarif_PathOutsideRoot_IsFileUri()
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

            Assert.Equal("file:///D:/elsewhere/file.cs", (string?)Req(log, "runs[0].results[0].locations[0].physicalLocation.artifactLocation.uri"));
        }

        /// <summary>
        /// A rooted path with no drive sits outside the repo root, so it is reported as a file URI instead of throwing
        /// <see cref="UriFormatException"/> out of the whole run. <c>new Uri("/other/x.cs")</c> refuses a forward-slashed
        /// drive-less rooted path on Windows, which would take every other finding down with it.
        /// </summary>
        [Fact]
        public void ToSarif_DriveLessRootedPathOutsideRoot_IsFileUri()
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
                    new Finding { RuleId = "rule-1", Message = "Issue.", FilePath = @"\other\x.cs", severity = FindingSeverity.High }
                }
            });

            JObject log = JObject.Parse(SarifExport.ToSarif(run));

            Assert.Equal("file:///other/x.cs", (string?)Req(log, "runs[0].results[0].locations[0].physicalLocation.artifactLocation.uri"));
        }

        /// <summary>
        /// A UNC path outside the root is reported as a file URI with the server as the authority, rather than throwing
        /// <see cref="UriFormatException"/> out of the whole run. <c>new Uri("//server/share/x.cs")</c> has no scheme for
        /// <see cref="Uri"/> to read on Windows, so a single such finding would end the export.
        /// </summary>
        [Fact]
        public void ToSarif_UncPathOutsideRoot_IsFileUri()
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
                    new Finding { RuleId = "rule-1", Message = "Issue.", FilePath = @"\\server\share\x.cs", severity = FindingSeverity.High }
                }
            });

            JObject log = JObject.Parse(SarifExport.ToSarif(run));

            Assert.Equal("file://server/share/x.cs", (string?)Req(log, "runs[0].results[0].locations[0].physicalLocation.artifactLocation.uri"));
        }

        /// <summary>
        /// The hand-built absolute file URI still percent-encodes a space and a hash in each segment, so a real path
        /// outside the root stays a single valid reference instead of being split at the hash or left with a raw space.
        /// </summary>
        [Fact]
        public void ToSarif_DriveLessRootedPathWithSpaceAndHash_IsPercentEncoded()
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
                    new Finding { RuleId = "rule-1", Message = "Issue.", FilePath = @"\logs\My Run#1\x.cs", severity = FindingSeverity.High }
                }
            });

            JObject log = JObject.Parse(SarifExport.ToSarif(run));

            Assert.Equal("file:///logs/My%20Run%231/x.cs", (string?)Req(log, "runs[0].results[0].locations[0].physicalLocation.artifactLocation.uri"));
        }

        /// <summary>
        /// A finding in a file whose name contains a space is reported with the space percent-encoded. SARIF requires
        /// artifactLocation.uri to be a valid URI reference, and a raw space is not one, so an upload with the space
        /// left bare could be rejected or pin the finding to a file nobody can find.
        /// </summary>
        [Fact]
        public void ToSarif_PathWithSpace_IsPercentEncoded()
        {
            ComplianceRun run = new ComplianceRun
            {
                Id = "run-9",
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
                    new Finding { RuleId = "rule-1", Message = "Issue.", FilePath = @"C:\repo\docs\My Policy.md", severity = FindingSeverity.High }
                }
            });

            JObject log = JObject.Parse(SarifExport.ToSarif(run));

            Assert.Equal("docs/My%20Policy.md", (string?)Req(log, "runs[0].results[0].locations[0].physicalLocation.artifactLocation.uri"));
        }

        /// <summary>
        /// A finding in a file whose name contains a hash is reported with the hash percent-encoded instead of being
        /// read as a fragment. Left bare, <c>src/a#b.cs</c> names the file <c>src/a</c> with fragment <c>b.cs</c>, so the
        /// location would point at a file that does not exist.
        /// </summary>
        [Fact]
        public void ToSarif_PathWithHash_IsPercentEncoded()
        {
            ComplianceRun run = new ComplianceRun
            {
                Id = "run-10",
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
                    new Finding { RuleId = "rule-1", Message = "Issue.", FilePath = @"C:\repo\src\a#b.cs", severity = FindingSeverity.High }
                }
            });

            JObject log = JObject.Parse(SarifExport.ToSarif(run));

            Assert.Equal("src/a%23b.cs", (string?)Req(log, "runs[0].results[0].locations[0].physicalLocation.artifactLocation.uri"));
        }

        /// <summary>
        /// A run that was given no repository root still reports the finding's own path with forward slashes and
        /// nothing trimmed from it. Scans run without a root would otherwise lose the location of the problem, leaving
        /// nobody able to tell which file to open.
        /// </summary>
        [Fact]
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
