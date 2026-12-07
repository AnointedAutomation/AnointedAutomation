// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Tests for <see cref="ComplianceJson"/>: round trip, wire names, null handling and the disclaimer.
    /// </summary>
    public class ComplianceJsonTests
    {
        [Fact]
        /// <summary>
        /// Verifies that a run with every status, a finding and an evidence item round-trips member by member.
        /// </summary>
        public void SerializeDeserialize_RoundTripsEveryMember()
        {
            ComplianceRun original = FullRun();

            string json = ComplianceJson.Serialize(original);
            ComplianceRun copy = ComplianceJson.Deserialize(json);

            Assert.Equal(original.Id, copy.Id);
            Assert.Equal(original.framework, copy.framework);
            Assert.Equal(original.startedAt, copy.startedAt);
            Assert.Equal(original.startedAt.Offset, copy.startedAt.Offset);
            Assert.Equal(original.finishedAt, copy.finishedAt);
            Assert.Equal(original.finishedAt.Offset, copy.finishedAt.Offset);
            Assert.Equal(original.RootPath, copy.RootPath);
            Assert.Equal(original.ToolVersion, copy.ToolVersion);
            Assert.Equal(original.Disclaimer, copy.Disclaimer);
            Assert.Equal(original.Controls.Count, copy.Controls.Count);

            for (int i = 0; i < original.Controls.Count; i++)
            {
                ControlResult expected = original.Controls[i];
                ControlResult actual = copy.Controls[i];

                Assert.Equal(expected.ControlId, actual.ControlId);
                Assert.Equal(expected.Title, actual.Title);
                Assert.Equal(expected.status, actual.status);
                Assert.Equal(expected.Findings.Count, actual.Findings.Count);
                Assert.Equal(expected.Evidence.Count, actual.Evidence.Count);
                Assert.Equal(expected.HumanEvidenceChecklist, actual.HumanEvidenceChecklist);

                for (int f = 0; f < expected.Findings.Count; f++)
                {
                    Assert.Equal(expected.Findings[f].RuleId, actual.Findings[f].RuleId);
                    Assert.Equal(expected.Findings[f].Message, actual.Findings[f].Message);
                    Assert.Equal(expected.Findings[f].FilePath, actual.Findings[f].FilePath);
                    Assert.Equal(expected.Findings[f].line, actual.Findings[f].line);
                    Assert.Equal(expected.Findings[f].severity, actual.Findings[f].severity);
                    Assert.Equal(expected.Findings[f].Remediation, actual.Findings[f].Remediation);
                }

                for (int e = 0; e < expected.Evidence.Count; e++)
                {
                    Assert.Equal(expected.Evidence[e].Kind, actual.Evidence[e].Kind);
                    Assert.Equal(expected.Evidence[e].Description, actual.Evidence[e].Description);
                    Assert.Equal(expected.Evidence[e].FilePath, actual.Evidence[e].FilePath);
                    Assert.Equal(expected.Evidence[e].line, actual.Evidence[e].line);
                }
            }
        }

        [Fact]
        /// <summary>
        /// Verifies the exact JSON wire names and that enums are written as their names.
        /// </summary>
        public void Serialize_UsesExactWireNames()
        {
            ComplianceRun run = new ComplianceRun
            {
                Id = "run-2",
                framework = ComplianceFramework.Hipaa,
                startedAt = new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero),
                finishedAt = new DateTimeOffset(2026, 12, 7, 9, 1, 0, TimeSpan.Zero),
                RootPath = "/repo",
                ToolVersion = "1.0.0",
                Controls = new List<ControlResult>
                {
                    new ControlResult
                    {
                        ControlId = "164.308",
                        Title = "Access management",
                        status = ControlStatus.NeedsHumanEvidence,
                        HumanEvidenceChecklist = new List<string> { "Signed access review" }
                    }
                }
            };

            string json = ComplianceJson.Serialize(run);
            JObject root = JObject.Parse(json);

            Assert.Equal(
                new[] { "id", "framework", "startedAt", "finishedAt", "rootPath", "toolVersion", "controls", "disclaimer" },
                root.Properties().Select(property => property.Name).ToArray());

            JToken? framework = root["framework"];
            Assert.NotNull(framework);
            Assert.Equal("Hipaa", framework!.ToString());

            JToken? controls = root["controls"];
            Assert.NotNull(controls);
            JToken control = controls![0]!;
            JToken? status = control["status"];
            Assert.NotNull(status);
            Assert.Equal("NeedsHumanEvidence", status!.ToString());
        }

        [Fact]
        /// <summary>
        /// Verifies that a null run is refused.
        /// </summary>
        public void Serialize_NullRun_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ComplianceJson.Serialize(null!));
        }

        [Fact]
        /// <summary>
        /// Verifies that null JSON is refused.
        /// </summary>
        public void Deserialize_NullJson_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ComplianceJson.Deserialize(null!));
        }

        [Fact]
        /// <summary>
        /// Verifies that the JSON literal null is not a run.
        /// </summary>
        public void Deserialize_LiteralNull_Throws()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Deserialize("null"));

            Assert.Equal("Not a compliance run.", exception.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that serializing an invalid run throws before anything is written.
        /// </summary>
        public void Serialize_InvalidRun_Throws()
        {
            ComplianceRun run = FullRun();
            run.Controls.Add(new ControlResult { ControlId = "BAD", status = ControlStatus.Pass, Findings = new List<Finding> { new Finding { RuleId = "X" } } });

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Serialize(run));

            Assert.Equal("Control BAD is Pass but has findings.", exception.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that a run carries the readiness disclaimer by default and in its JSON.
        /// </summary>
        public void Disclaimer_DefaultsToDisclaimerText()
        {
            ComplianceRun run = FullRun();
            run.Disclaimer = ComplianceRun.DisclaimerText;

            string json = ComplianceJson.Serialize(run);

            Assert.Equal(ComplianceRun.DisclaimerText, new ComplianceRun().Disclaimer);
            Assert.Contains(ComplianceRun.DisclaimerText, json);
        }

        /// <summary>
        /// Builds a run with one control of every status, plus a finding and an evidence item.
        /// </summary>
        /// <returns>A valid run that covers every status.</returns>
        private static ComplianceRun FullRun()
        {
            ControlResult failing = new ControlResult
            {
                ControlId = "CC6.1",
                Title = "Logical access",
                status = ControlStatus.Fail,
                Findings = new List<Finding>
                {
                    new Finding
                    {
                        RuleId = "AC-01",
                        Message = "No branch protection",
                        FilePath = ".github/workflows/build.yml",
                        line = 42,
                        severity = FindingSeverity.High,
                        Remediation = "Protect the default branch."
                    }
                },
                Evidence = new List<EvidenceItem>
                {
                    new EvidenceItem
                    {
                        Kind = "workflow",
                        Description = "Build workflow without a protection rule",
                        FilePath = ".github/workflows/build.yml",
                        line = 42
                    }
                }
            };

            return new ComplianceRun
            {
                Id = "run-1",
                framework = ComplianceFramework.Soc2,
                startedAt = new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.FromHours(-5)),
                finishedAt = new DateTimeOffset(2026, 12, 7, 9, 30, 0, TimeSpan.FromHours(-5)),
                RootPath = "/repo",
                ToolVersion = "1.0.0",
                Controls = new List<ControlResult>
                {
                    new ControlResult { ControlId = "CC1.1", Title = "Pass control", status = ControlStatus.Pass },
                    failing,
                    new ControlResult { ControlId = "CC2.1", Title = "Partial control", status = ControlStatus.Partial },
                    new ControlResult
                    {
                        ControlId = "CC3.1",
                        Title = "Human evidence control",
                        status = ControlStatus.NeedsHumanEvidence,
                        HumanEvidenceChecklist = new List<string> { "Signed access review", "Vendor attestation" }
                    },
                    new ControlResult { ControlId = "CC4.1", Title = "Not applicable control", status = ControlStatus.NotApplicable }
                }
            };
        }
    }
}
