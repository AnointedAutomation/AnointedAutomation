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

        /// <summary>
        /// The four-letter text null is fed in, which is valid JSON that describes no object at all, and the reader must
        /// report that this is not a compliance run. Without this check the reader could hand back a default-filled run,
        /// inventing an empty report that looks like a clean audit of nothing.
        /// </summary>
        [Fact]
        public void Deserialize_LiteralNull_Throws()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Deserialize("null"));

            Assert.Equal("Not a compliance run.", exception.Message);
        }

        /// <summary>
        /// A caller supplies no JSON text to read, and the deserializer must refuse it with an argument error rather
        /// than passing the missing text into the parser. A clear "you gave me nothing" error stops a caller from
        /// mistaking a bug in their own code for a corrupt or unreadable compliance file.
        /// </summary>
        [Fact]
        public void Deserialize_NullJson_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ComplianceJson.Deserialize(NullArgument.Of<string>()));
        }

        /// <summary>
        /// A freshly created run is checked for the standard readiness disclaimer, and the text must both be the
        /// documented wording and be present in the serialized output. This keeps every report honest about the fact
        /// that it records automated checks and is not itself a certification, protecting readers from over-reading it.
        /// </summary>
        [Fact]
        public void Disclaimer_DefaultsToDisclaimerText()
        {
            ComplianceRun run = FullRun();

            string json = ComplianceJson.Serialize(run);

            Assert.Equal(ComplianceRun.DisclaimerText, new ComplianceRun().Disclaimer);
            Assert.Contains(ComplianceRun.DisclaimerText, json);
        }
        /// <summary>
        /// A run containing one control of every status, a fully populated finding and an evidence item is written to
        /// JSON and read back, then compared member by member, including the original timezone offset on the
        /// timestamps. Every detail must survive, because a silently dropped file path, line number or severity would
        /// leave an auditor holding a report that points at nothing.
        /// </summary>
        [Fact]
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
            Assert.Equal(ComplianceRun.Disclaimer, copy.Disclaimer);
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

        /// <summary>
        /// An otherwise complete run has one contradictory control added, marked passing while carrying a finding,
        /// and serializing must fail, naming that control and the problem. Writing is blocked before any output is
        /// produced, so an invalid record can never reach a file, an upload or another team's dashboard.
        /// </summary>
        [Fact]
        public void Serialize_InvalidRun_Throws()
        {
            ComplianceRun run = FullRun();
            run.Controls.Add(new ControlResult { ControlId = "BAD", status = ControlStatus.Pass, Findings = new List<Finding> { new Finding { RuleId = "X" } } });

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Serialize(run));

            Assert.Equal("Control BAD is Pass but has findings.", exception.Message);
        }

        /// <summary>
        /// A caller passes no run at all, and the serializer must reject it with a clear argument error. Failing
        /// immediately with a message about the caller's mistake is far easier to diagnose than a vague crash deeper in
        /// the library while a report was being written.
        /// </summary>
        [Fact]
        public void Serialize_NullRun_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ComplianceJson.Serialize(NullArgument.Of<ComplianceRun>()));
        }

        /// <summary>
        /// A run is serialized and the JSON object is inspected directly: the top-level keys must appear in exactly the
        /// documented order and names, and the framework and status must be written as readable words rather than
        /// numbers. Other tools and stored reports read these field names, so a rename or a switch to numeric enums
        /// would break their parsers and turn every earlier file into gibberish.
        /// </summary>
        [Fact]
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
                new[] { "id", "framework", "startedAt", "finishedAt", "rootPath", "toolVersion", "controls", "scanScope", "disclaimer" },
                root.Properties().Select(property => property.Name).ToArray());

            JToken? framework = root["framework"];
            Assert.NotNull(framework);
            Assert.Equal("Hipaa", framework.ToString());

            JToken? controls = root["controls"];
            Assert.NotNull(controls);
            JToken? control = controls[0];
            Assert.NotNull(control);
            JToken? status = control["status"];
            Assert.NotNull(status);
            Assert.Equal("NeedsHumanEvidence", status.ToString());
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
