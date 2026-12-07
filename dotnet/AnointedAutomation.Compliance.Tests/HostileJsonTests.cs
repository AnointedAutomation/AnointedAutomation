// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Tests that hand edited or hostile JSON cannot produce a run that contradicts itself: integer enums, explicit
    /// nulls, unvalidated findings and evidence, and a blanked disclaimer.
    /// </summary>
    public class HostileJsonTests
    {
        [Fact]
        /// <summary>
        /// Verifies that an integer status is refused instead of becoming an undefined enum member.
        /// </summary>
        public void Deserialize_IntegerStatus_Throws()
        {
            string json = "{\"id\":\"run-1\",\"framework\":\"Soc2\","
                + "\"startedAt\":\"2026-12-07T11:00:00+00:00\",\"finishedAt\":\"2026-12-07T11:05:00+00:00\","
                + "\"rootPath\":\"/repo\",\"toolVersion\":\"1.0.0\","
                + "\"controls\":[{\"controlId\":\"CC6.1\",\"title\":\"t\",\"status\":99}]}";

            Assert.Throws<JsonSerializationException>(() => ComplianceJson.Deserialize(json));
        }

        [Fact]
        /// <summary>
        /// Verifies that an integer framework is refused instead of becoming an undefined enum member.
        /// </summary>
        public void Deserialize_IntegerFramework_Throws()
        {
            string json = "{\"id\":\"run-1\",\"framework\":42,\"controls\":[]}";

            Assert.Throws<JsonSerializationException>(() => ComplianceJson.Deserialize(json));
        }

        [Fact]
        /// <summary>
        /// Verifies that a null control list is a validation error, not a NullReferenceException.
        /// </summary>
        public void Deserialize_NullControls_ThrowsInvalidOperation()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => ComplianceJson.Deserialize("{\"framework\":\"Soc2\",\"controls\":null}"));

            Assert.Equal("The run has no control list.", exception.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that a null entry in the control list is refused.
        /// </summary>
        public void Deserialize_NullControlEntry_ThrowsInvalidOperation()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => ComplianceJson.Deserialize("{\"framework\":\"Soc2\",\"controls\":[null]}"));

            Assert.Equal("The run holds a null control at index 0.", exception.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that an explicit null finding list on a control is refused.
        /// </summary>
        public void Deserialize_NullFindings_ThrowsInvalidOperation()
        {
            string json = "{\"framework\":\"Soc2\",\"controls\":[{\"controlId\":\"CC6.1\",\"status\":\"Fail\",\"findings\":null}]}";

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Deserialize(json));

            Assert.Equal("Control CC6.1 has no findings list.", exception.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that an explicit null evidence list on a control is refused.
        /// </summary>
        public void Deserialize_NullEvidence_ThrowsInvalidOperation()
        {
            string json = "{\"framework\":\"Soc2\",\"controls\":[{\"controlId\":\"CC6.1\",\"status\":\"Fail\",\"evidence\":null}]}";

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Deserialize(json));

            Assert.Equal("Control CC6.1 has no evidence list.", exception.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that an explicit null human evidence checklist on a control is refused.
        /// </summary>
        public void Deserialize_NullHumanEvidenceChecklist_ThrowsInvalidOperation()
        {
            string json = "{\"framework\":\"Soc2\",\"controls\":[{\"controlId\":\"CC6.1\",\"status\":\"Fail\",\"humanEvidenceChecklist\":null}]}";

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Deserialize(json));

            Assert.Equal("Control CC6.1 has no human evidence checklist.", exception.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that a null entry in a control's finding list is refused.
        /// </summary>
        public void Deserialize_NullFindingEntry_ThrowsInvalidOperation()
        {
            string json = "{\"framework\":\"Soc2\",\"controls\":[{\"controlId\":\"CC6.1\",\"status\":\"Fail\",\"findings\":[null]}]}";

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Deserialize(json));

            Assert.Equal("Control CC6.1 holds a null finding at index 0.", exception.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that a null entry in a control's evidence list is refused.
        /// </summary>
        public void Deserialize_NullEvidenceEntry_ThrowsInvalidOperation()
        {
            string json = "{\"framework\":\"Soc2\",\"controls\":[{\"controlId\":\"CC6.1\",\"status\":\"Fail\",\"evidence\":[null]}]}";

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Deserialize(json));

            Assert.Equal("Control CC6.1 holds a null evidence item at index 0.", exception.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that a null entry in the human evidence checklist is refused.
        /// </summary>
        public void Deserialize_NullHumanEvidenceEntry_ThrowsInvalidOperation()
        {
            string json = "{\"framework\":\"Soc2\",\"controls\":[{\"controlId\":\"CC6.1\",\"status\":\"NeedsHumanEvidence\","
                + "\"humanEvidenceChecklist\":[null]}]}";

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Deserialize(json));

            Assert.Equal("Control CC6.1 holds a null human evidence item at index 0.", exception.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that an undefined framework value is refused by the run.
        /// </summary>
        public void RunValidate_UndefinedFramework_Throws()
        {
            ComplianceRun run = ValidRun();
            run.framework = (ComplianceFramework)42;

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => run.Validate());

            Assert.Equal("The run has framework value 42, which is not defined.", exception.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that an undefined status value is refused by the control.
        /// </summary>
        public void ControlValidate_UndefinedStatus_Throws()
        {
            ControlResult control = new ControlResult
            {
                ControlId = "CC6.1",
                status = (ControlStatus)99
            };

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => control.Validate());

            Assert.Equal("Control CC6.1 has status value 99, which is not defined.", exception.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that a finding without a severity, without a rule id, or with a negative line fails validation.
        /// </summary>
        public void FindingValidate_InvalidMembers_Throw()
        {
            Finding noSeverity = new Finding { RuleId = "AC-01", severity = FindingSeverity.Unknown };
            InvalidOperationException severityException = Assert.Throws<InvalidOperationException>(() => noSeverity.Validate());
            Assert.Equal("Finding AC-01 has no severity.", severityException.Message);

            Finding noRuleId = new Finding { RuleId = "  ", severity = FindingSeverity.High };
            InvalidOperationException ruleException = Assert.Throws<InvalidOperationException>(() => noRuleId.Validate());
            Assert.Equal("A finding has no rule id.", ruleException.Message);

            Finding negativeLine = new Finding { RuleId = "AC-01", severity = FindingSeverity.High, line = -1 };
            InvalidOperationException lineException = Assert.Throws<InvalidOperationException>(() => negativeLine.Validate());
            Assert.Equal("Finding AC-01 has line -1, which is negative.", lineException.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that a finding with a severity cast from outside the enum fails validation, and that an empty rule id
        /// is still reported before the severity.
        /// </summary>
        public void FindingValidate_UndefinedSeverity_Throws()
        {
            Finding finding = new Finding { RuleId = "AC-01", severity = (FindingSeverity)99, line = 0 };

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => finding.Validate());

            Assert.Contains("AC-01", exception.Message);
            Assert.Equal("Finding AC-01 has an undefined severity 99.", exception.Message);

            Finding noRuleId = new Finding { RuleId = string.Empty, severity = (FindingSeverity)99 };
            InvalidOperationException ruleException = Assert.Throws<InvalidOperationException>(() => noRuleId.Validate());

            Assert.Equal("A finding has no rule id.", ruleException.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that a run holding a finding with an undefined severity is refused by validation before the
        /// serializer runs, so callers see the documented InvalidOperationException and not a JsonSerializationException.
        /// </summary>
        public void Serialize_UndefinedFindingSeverity_ThrowsInvalidOperation()
        {
            ComplianceRun run = ValidRun();
            run.Controls.Add(new ControlResult
            {
                ControlId = "CC6.1",
                Title = "Logical access",
                status = ControlStatus.Fail,
                Findings = new List<Finding> { new Finding { RuleId = "AC-01", severity = (FindingSeverity)99 } }
            });

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Serialize(run));

            Assert.Contains("AC-01", exception.Message);
            Assert.Equal("Finding AC-01 has an undefined severity 99.", exception.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that a control validates every finding it holds.
        /// </summary>
        public void ControlValidate_InvalidFinding_Throws()
        {
            ControlResult control = new ControlResult
            {
                ControlId = "CC6.1",
                status = ControlStatus.Fail,
                Findings = new List<Finding> { new Finding { RuleId = "AC-01", severity = FindingSeverity.Unknown } }
            };

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => control.Validate());

            Assert.Equal("Finding AC-01 has no severity.", exception.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that an evidence item with a negative line fails validation, both alone and through a control.
        /// </summary>
        public void EvidenceValidate_NegativeLine_Throws()
        {
            EvidenceItem item = new EvidenceItem { Kind = "workflow", line = -1 };
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => item.Validate());
            Assert.Equal("Evidence workflow has line -1, which is negative.", exception.Message);

            ControlResult control = new ControlResult
            {
                ControlId = "CC6.1",
                status = ControlStatus.Fail,
                Evidence = new List<EvidenceItem> { item }
            };

            InvalidOperationException controlException = Assert.Throws<InvalidOperationException>(() => control.Validate());
            Assert.Equal("Evidence workflow has line -1, which is negative.", controlException.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that an empty disclaimer on the wire cannot survive a round trip: the canonical text is restored.
        /// </summary>
        public void Deserialize_BlankDisclaimer_KeepsCanonicalText()
        {
            ComplianceRun original = ValidRun();
            JObject root = JObject.Parse(ComplianceJson.Serialize(original));
            root["disclaimer"] = string.Empty;

            ComplianceRun copy = ComplianceJson.Deserialize(root.ToString());

            Assert.Equal(ComplianceRun.DisclaimerText, copy.Disclaimer);

            string json = ComplianceJson.Serialize(copy);
            JToken? disclaimer = JObject.Parse(json)["disclaimer"];
            Assert.NotNull(disclaimer);
            Assert.Equal(ComplianceRun.DisclaimerText, disclaimer!.ToString());
        }

        [Fact]
        /// <summary>
        /// Verifies that a substituted disclaimer is ignored and the canonical text is kept.
        /// </summary>
        public void Deserialize_CustomDisclaimer_KeepsCanonicalText()
        {
            ComplianceRun original = ValidRun();
            JObject root = JObject.Parse(ComplianceJson.Serialize(original));
            root["disclaimer"] = "Certified by Anointed Automation.";

            ComplianceRun copy = ComplianceJson.Deserialize(root.ToString());

            Assert.Equal(ComplianceRun.DisclaimerText, copy.Disclaimer);
        }

        /// <summary>
        /// Builds a minimal run that validates.
        /// </summary>
        /// <returns>A valid run with no controls.</returns>
        private static ComplianceRun ValidRun()
        {
            return new ComplianceRun
            {
                Id = "run-1",
                framework = ComplianceFramework.Soc2,
                startedAt = new DateTimeOffset(2026, 12, 7, 11, 0, 0, TimeSpan.Zero),
                finishedAt = new DateTimeOffset(2026, 12, 7, 11, 5, 0, TimeSpan.Zero),
                RootPath = "/repo",
                ToolVersion = "1.0.0"
            };
        }
    }
}
