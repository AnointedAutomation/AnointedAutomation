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
        /// <summary>
        /// A hand-edited file gives a control the number 99 instead of a status name, and reading it must fail outright
        /// rather than storing an undefined value. If the number were accepted, later checks comparing against known
        /// statuses would treat the control as neither pass nor fail, and a real problem could slip through untriaged.
        /// </summary>
        [Fact]
        public void Deserialize_IntegerStatus_Throws()
        {
            string json = "{\"id\":\"run-1\",\"framework\":\"Soc2\","
                + "\"startedAt\":\"2026-12-07T11:00:00+00:00\",\"finishedAt\":\"2026-12-07T11:05:00+00:00\","
                + "\"rootPath\":\"/repo\",\"toolVersion\":\"1.0.0\","
                + "\"controls\":[{\"controlId\":\"CC6.1\",\"title\":\"t\",\"status\":99}]}";

            Assert.Throws<JsonSerializationException>(() => ComplianceJson.Deserialize(json));
        }

        /// <summary>
        /// A run claims framework number 42, which no standard corresponds to, and reading it must be refused. Accepting
        /// it would let a report assert compliance with a framework that does not exist, which is meaningless to an
        /// auditor and impossible to verify.
        /// </summary>
        [Fact]
        public void Deserialize_IntegerFramework_Throws()
        {
            string json = "{\"id\":\"run-1\",\"framework\":42,\"controls\":[]}";

            Assert.Throws<JsonSerializationException>(() => ComplianceJson.Deserialize(json));
        }

        /// <summary>
        /// A file states that its control list is null, and reading it must produce the documented validation error
        /// about a missing list rather than crashing while building the report. A predictable message means a broken
        /// file is reported as bad data instead of looking like a defect in the product.
        /// </summary>
        [Fact]
        public void Deserialize_NullControls_ThrowsInvalidOperation()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => ComplianceJson.Deserialize("{\"framework\":\"Soc2\",\"controls\":null}"));

            Assert.Equal("The run has no control list.", exception.Message);
        }

        /// <summary>
        /// The control list contains a null entry instead of a control, and the reader must reject it while naming the
        /// position where the bad entry sits. Pointing at the exact slot lets someone repair a hand-edited file directly
        /// instead of guessing which of many entries is broken.
        /// </summary>
        [Fact]
        public void Deserialize_NullControlEntry_ThrowsInvalidOperation()
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => ComplianceJson.Deserialize("{\"framework\":\"Soc2\",\"controls\":[null]}"));

            Assert.Equal("The run holds a null control at index 0.", exception.Message);
        }

        /// <summary>
        /// A failing control declares its findings list as null, and the reader must say the list is missing rather
        /// than treat the absence as "no findings". The distinction matters: a blank list means genuinely clean, while
        /// null means the information was never supplied, and confusing the two would hide unrecorded defects.
        /// </summary>
        [Fact]
        public void Deserialize_NullFindings_ThrowsInvalidOperation()
        {
            string json = "{\"framework\":\"Soc2\",\"controls\":[{\"controlId\":\"CC6.1\",\"status\":\"Fail\",\"findings\":null}]}";

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Deserialize(json));

            Assert.Equal("Control CC6.1 has no findings list.", exception.Message);
        }

        /// <summary>
        /// The same missing-list rule is checked for a control's evidence collection, which arrives as null and must be
        /// refused with a message naming the control. Evidence is what backs a verdict up, so a report that quietly
        /// treats absent evidence as none at all would be asserting conclusions nothing supports.
        /// </summary>
        [Fact]
        public void Deserialize_NullEvidence_ThrowsInvalidOperation()
        {
            string json = "{\"framework\":\"Soc2\",\"controls\":[{\"controlId\":\"CC6.1\",\"status\":\"Fail\",\"evidence\":null}]}";

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Deserialize(json));

            Assert.Equal("Control CC6.1 has no evidence list.", exception.Message);
        }

        /// <summary>
        /// A control's human evidence checklist is sent as an explicit null and must be rejected by name. Otherwise a
        /// control could sit awaiting documents while the report holds no reminder of what anyone was supposed to
        /// gather, and the obligation would disappear without a trace.
        /// </summary>
        [Fact]
        public void Deserialize_NullHumanEvidenceChecklist_ThrowsInvalidOperation()
        {
            string json = "{\"framework\":\"Soc2\",\"controls\":[{\"controlId\":\"CC6.1\",\"status\":\"Fail\",\"humanEvidenceChecklist\":null}]}";

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Deserialize(json));

            Assert.Equal("Control CC6.1 has no human evidence checklist.", exception.Message);
        }

        /// <summary>
        /// A control's findings list contains a null in place of a finding, and the reader must refuse it and identify
        /// the index of the offending slot. A nameless blank entry could otherwise reach a summary where it counts as a
        /// defect that no one can open, investigate or fix.
        /// </summary>
        [Fact]
        public void Deserialize_NullFindingEntry_ThrowsInvalidOperation()
        {
            string json = "{\"framework\":\"Soc2\",\"controls\":[{\"controlId\":\"CC6.1\",\"status\":\"Fail\",\"findings\":[null]}]}";

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Deserialize(json));

            Assert.Equal("Control CC6.1 holds a null finding at index 0.", exception.Message);
        }

        /// <summary>
        /// A null entry appears inside a control's evidence list, and the reader must reject it while naming the
        /// position. Evidence rows are what a reviewer clicks to confirm a claim, so a blank one would render as an
        /// unexplained gap in the supporting material.
        /// </summary>
        [Fact]
        public void Deserialize_NullEvidenceEntry_ThrowsInvalidOperation()
        {
            string json = "{\"framework\":\"Soc2\",\"controls\":[{\"controlId\":\"CC6.1\",\"status\":\"Fail\",\"evidence\":[null]}]}";

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Deserialize(json));

            Assert.Equal("Control CC6.1 holds a null evidence item at index 0.", exception.Message);
        }

        /// <summary>
        /// A control awaiting human evidence lists a null item in its checklist, which must be refused with the index
        /// of the bad entry. A blank checklist line is an instruction to collect nothing in particular, so it would
        /// leave the responsible person with an impossible task and no indication of what was meant.
        /// </summary>
        [Fact]
        public void Deserialize_NullHumanEvidenceEntry_ThrowsInvalidOperation()
        {
            string json = "{\"framework\":\"Soc2\",\"controls\":[{\"controlId\":\"CC6.1\",\"status\":\"NeedsHumanEvidence\","
                + "\"humanEvidenceChecklist\":[null]}]}";

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Deserialize(json));

            Assert.Equal("Control CC6.1 holds a null human evidence item at index 0.", exception.Message);
        }

        /// <summary>
        /// A run built in code has its framework forced to the undefined number 42 and is validated, which must fail and
        /// quote that number back. Echoing the offending value makes a corrupt or tampered file obvious to whoever is
        /// reading the error, rather than leaving them to wonder which framework the report meant.
        /// </summary>
        [Fact]
        public void RunValidate_UndefinedFramework_Throws()
        {
            ComplianceRun run = ValidRun();
            run.framework = (ComplianceFramework)42;

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => run.Validate());

            Assert.Equal("The run has framework value 42, which is not defined.", exception.Message);
        }

        /// <summary>
        /// A control is given status number 99, which matches no defined outcome, and validation must reject it and
        /// name that number. Undefined values can arrive from corrupted storage or hand editing, and silently treating
        /// one as a valid verdict would misreport the state of a control nobody can actually classify.
        /// </summary>
        [Fact]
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

        /// <summary>
        /// Three separately malformed findings are validated one after another: one with no severity, one with a blank
        /// rule identifier, and one pointing at a negative line. Each must fail with its own precise message, because a
        /// finding that cannot be prioritised, traced to a rule, or located in a file is useless to whoever must act
        /// on it.
        /// </summary>
        [Fact]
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

        /// <summary>
        /// A finding carries severity number 99 and must be rejected with a message quoting the rule and the bad value.
        /// The same test then removes the rule identifier and checks that the missing identifier is reported first, so
        /// whoever reads the error is told the most fundamental problem rather than a symptom further down.
        /// </summary>
        [Fact]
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

        /// <summary>
        /// A run containing a finding with severity number 99 is serialized, and the write must fail with the library's
        /// documented validation error rather than the JSON library's own serialization error. Keeping that promise
        /// means callers handling a bad report get one predictable failure and do not have to guess which layer threw.
        /// </summary>
        [Fact]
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

        /// <summary>
        /// A failing control holds a finding with no severity, and validating the control must surface that finding's
        /// own complaint. This proves a control checks everything it contains, so a nested problem cannot be hidden
        /// behind a control whose own status field happens to look acceptable.
        /// </summary>
        [Fact]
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

        /// <summary>
        /// An evidence item points at line minus one, and the same item is then validated twice: on its own and as part
        /// of a control. Both routes must raise the identical complaint, since a reference to a line that cannot exist
        /// sends a reviewer hunting through a file for a location that was never really there.
        /// </summary>
        [Fact]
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

        /// <summary>
        /// A report file has its disclaimer emptied out, and reading then re-writing it must restore the standard text
        /// both in the object and on the wire. The disclaimer is what tells a reader the report is automated evidence
        /// rather than an official certification, so it must not be removable by editing the file.
        /// </summary>
        [Fact]
        public void Deserialize_BlankDisclaimer_KeepsCanonicalText()
        {
            ComplianceRun original = ValidRun();
            JObject root = JObject.Parse(ComplianceJson.Serialize(original));
            root["disclaimer"] = string.Empty;

            ComplianceRun copy = ComplianceJson.Deserialize(root.ToString());

            Assert.Equal(ComplianceRun.DisclaimerText, copy.Disclaimer);

            string json = ComplianceJson.Serialize(copy);
            JToken? disclaimer = JObject.Parse(json)["disclaimer"];
            JToken present = Assert.IsAssignableFrom<JToken>(disclaimer);
            Assert.Equal(ComplianceRun.DisclaimerText, present.ToString());
        }

        /// <summary>
        /// Someone replaces the disclaimer with the words "Certified by Anointed Automation.", and reading the file
        /// must discard that sentence in favour of the standard wording. This is the forgery case: without it, anyone
        /// could hand a customer a report carrying a certification claim the tool never made.
        /// </summary>
        [Fact]
        public void Deserialize_CustomDisclaimer_KeepsCanonicalText()
        {
            ComplianceRun original = ValidRun();
            JObject root = JObject.Parse(ComplianceJson.Serialize(original));
            root["disclaimer"] = "Certified by Anointed Automation.";

            ComplianceRun copy = ComplianceJson.Deserialize(root.ToString());

            Assert.Equal(ComplianceRun.DisclaimerText, copy.Disclaimer);
        }

        /// <summary>
        /// A run arrives with its identifier explicitly null and must be refused by name. The identifier is how a
        /// report is tied back to the codebase and run it describes, so a null one would leave later tools and readers
        /// holding a record they cannot connect to anything.
        /// </summary>
        [Fact]
        public void Deserialize_NullRunId_ThrowsInvalidOperation()
        {
            string json = "{\"id\":null,\"framework\":\"Soc2\","
                + "\"startedAt\":\"2026-12-07T11:00:00+00:00\",\"finishedAt\":\"2026-12-07T11:05:00+00:00\","
                + "\"rootPath\":\"/repo\",\"toolVersion\":\"1.0.0\",\"controls\":[]}";

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Deserialize(json));

            Assert.Equal("The run has a null Id.", exception.Message);
        }

        /// <summary>
        /// A control's title is sent as an explicit null, and the reader must reject it while naming the control. The
        /// title is the plain-English description of what the requirement is, so a report missing it would present a
        /// verdict about a rule nobody can identify from the document alone.
        /// </summary>
        [Fact]
        public void Deserialize_NullControlTitle_ThrowsInvalidOperation()
        {
            string json = "{\"framework\":\"Soc2\","
                + "\"controls\":[{\"controlId\":\"CC6.1\",\"title\":null,\"status\":\"Fail\"}]}";

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Deserialize(json));

            Assert.Equal("Control CC6.1 has a null Title.", exception.Message);
        }

        /// <summary>
        /// A finding's message is explicitly null, and the reader must refuse it and quote the rule identifier. The
        /// message is the sentence telling a developer what is wrong, so a finding without one is an alert that points
        /// at a rule yet explains nothing about the actual defect.
        /// </summary>
        [Fact]
        public void Deserialize_NullFindingMessage_ThrowsInvalidOperation()
        {
            string json = "{\"framework\":\"Soc2\",\"controls\":[{\"controlId\":\"CC6.1\",\"title\":\"t\","
                + "\"status\":\"Fail\",\"findings\":[{\"ruleId\":\"AC-01\",\"message\":null,\"severity\":\"High\"}]}]}";

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Deserialize(json));

            Assert.Equal("Finding AC-01 has a null Message.", exception.Message);
        }

        /// <summary>
        /// An evidence item's kind is null, and the reader must reject it with a fixed message that does not try to
        /// print the missing kind. Evidence is grouped and summarised by kind, so a nameless entry would appear as an
        /// indistinguishable blank row and could not be filtered or explained in the report.
        /// </summary>
        [Fact]
        public void Deserialize_NullEvidenceKind_ThrowsInvalidOperation()
        {
            string json = "{\"framework\":\"Soc2\",\"controls\":[{\"controlId\":\"CC6.1\",\"title\":\"t\","
                + "\"status\":\"Fail\",\"evidence\":[{\"kind\":null,\"description\":\"d\"}]}]}";

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => ComplianceJson.Deserialize(json));

            Assert.Equal("An evidence item has a null Kind.", exception.Message);
        }

        /// <summary>
        /// Evidence that is not about any file, such as a signed attestation, is written and read back, and its file
        /// path must still be null afterwards. This confirms the stricter rules only apply to fields that must always
        /// be present, so legitimate records that have no file to point at continue to work normally.
        /// </summary>
        [Fact]
        public void Deserialize_FilelessEvidence_KeepsNullFilePath()
        {
            ComplianceRun run = ValidRun();
            run.Controls.Add(new ControlResult
            {
                ControlId = "CC6.1",
                Title = "Logical access",
                status = ControlStatus.Fail,
                Evidence = new List<EvidenceItem>
                {
                    new EvidenceItem { Kind = "attestation", Description = "Signed access review" }
                }
            });

            ComplianceRun copy = ComplianceJson.Deserialize(ComplianceJson.Serialize(run));

            Assert.Null(copy.Controls[0].Evidence[0].FilePath);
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
