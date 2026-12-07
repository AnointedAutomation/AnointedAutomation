// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Tests for the enums and the validation rules of a control and a run.
    /// </summary>
    public class ComplianceModelTests
    {
        /// <summary>
        /// A control's status falls back to its zero value whenever a caller forgets to set one, and here that value is
        /// asserted to be the named Unknown member. Because the project reserves zero for "not determined", an unset
        /// control is treated as undecided and stopped by validation instead of quietly being counted as a pass in the
        /// report an auditor reads.
        /// </summary>
        [Fact]
        public void ControlStatus_ValueZero_IsUnknown()
        {
            Assert.Equal("Unknown", Enum.GetName(typeof(ControlStatus), 0));
        }

        /// <summary>
        /// A finding's severity also falls back to its zero value when unfilled, and this asserts that zero is the named
        /// Unknown member rather than a real level. If zero were a genuine severity such as Low, a finding nobody had
        /// triaged would be printed as a minor note and a serious flaw would be dismissed as trivial.
        /// </summary>
        [Fact]
        public void FindingSeverity_ValueZero_IsUnknown()
        {
            Assert.Equal("Unknown", Enum.GetName(typeof(FindingSeverity), 0));
        }

        /// <summary>
        /// The same zero-value rule is checked for the framework a run is audited against, which must read Unknown when
        /// set to zero. Otherwise an unfinished run would silently be filed under a real standard such as SOC 2 and look
        /// like a compliance statement about a framework nobody actually assessed.
        /// </summary>
        [Fact]
        public void ComplianceFramework_ValueZero_IsUnknown()
        {
            Assert.Equal("Unknown", Enum.GetName(typeof(ComplianceFramework), 0));
        }

        /// <summary>
        /// A control marked as passing while still carrying a finding is submitted for validation, and the call is
        /// expected to fail with a message naming the control and both contradictory facts. This catches the worst kind
        /// of reporting bug: a known defect shipped to an auditor under the label "passing".
        /// </summary>
        [Fact]
        public void ControlValidate_PassWithFindings_Throws()
        {
            ControlResult control = new ControlResult
            {
                ControlId = "CC6.1",
                status = ControlStatus.Pass,
                Findings = new List<Finding> { new Finding { RuleId = "AC-01", Message = "No branch protection" } }
            };

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => control.Validate());

            Assert.Equal("Control CC6.1 is Pass but has findings.", exception.Message);
        }

        /// <summary>
        /// A control marked as passing but still listing human evidence that has not been collected is submitted, and
        /// validation must refuse it with a message saying the control needs that evidence. Without this, work that no
        /// person has yet verified would be reported as done, and the gap would only surface during an audit.
        /// </summary>
        [Fact]
        public void ControlValidate_PassWithHumanEvidence_Throws()
        {
            ControlResult control = new ControlResult
            {
                ControlId = "CC6.1",
                status = ControlStatus.Pass,
                HumanEvidenceChecklist = new List<string> { "Signed access review" }
            };

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => control.Validate());

            Assert.Equal("Control CC6.1 is Pass but needs human evidence.", exception.Message);
        }

        /// <summary>
        /// A control is marked as needing human evidence but given no checklist, and validation is expected to report
        /// that the checklist is missing. An empty checklist leaves no instruction for whoever must gather the proof, so
        /// the requirement would sit unfinished with no record of what was even asked for.
        /// </summary>
        [Fact]
        public void ControlValidate_NeedsHumanEvidenceWithoutChecklist_Throws()
        {
            ControlResult control = new ControlResult
            {
                ControlId = "CC6.1",
                status = ControlStatus.NeedsHumanEvidence
            };

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => control.Validate());

            Assert.Equal("Control CC6.1 needs human evidence but has no checklist.", exception.Message);
        }

        /// <summary>
        /// A control left at the default Unknown status is submitted, and validation is asserted to fail with a message
        /// saying the control has no status. This stops a half-filled control from appearing in the finished report
        /// where a reader would find a row with no verdict at all and no way to tell whether it passed.
        /// </summary>
        [Fact]
        public void ControlValidate_UnknownStatus_Throws()
        {
            ControlResult control = new ControlResult
            {
                ControlId = "CC6.1",
                status = ControlStatus.Unknown
            };

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => control.Validate());

            Assert.Equal("Control CC6.1 has no status.", exception.Message);
        }

        /// <summary>
        /// A control whose identifier is only blank spaces is submitted together with a finding, so it fails two rules
        /// at once, and the expected error is the missing identifier. This proves the identity check runs first: a
        /// nameless control cannot be traced back to a requirement, so nothing else about it is worth reporting yet.
        /// </summary>
        [Fact]
        public void ControlValidate_NoId_Throws()
        {
            ControlResult control = new ControlResult
            {
                ControlId = "   ",
                status = ControlStatus.Pass,
                Findings = new List<Finding> { new Finding { RuleId = "AC-01" } }
            };

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => control.Validate());

            Assert.Equal("A control has no id.", exception.Message);
        }

        /// <summary>
        /// The simplest legitimate outcome — a named control that passed and has nothing else attached — is validated
        /// and must not throw. This guards the opposite failure from the other cases: validation so strict that it
        /// blocks an honest clearest-case result and makes the tool unusable for its main purpose.
        /// </summary>
        [Fact]
        public void ControlValidate_CleanPass_DoesNotThrow()
        {
            ControlResult control = new ControlResult
            {
                ControlId = "CC6.1",
                status = ControlStatus.Pass
            };

            control.Validate();
        }

        /// <summary>
        /// A failing control that carries a critical finding is validated and must be accepted. Failure is a normal,
        /// expected result, so this confirms the rules do not reject the very evidence the product exists to record,
        /// which would push teams back to reporting problems informally.
        /// </summary>
        [Fact]
        public void ControlValidate_FailWithFinding_DoesNotThrow()
        {
            ControlResult control = new ControlResult
            {
                ControlId = "CC6.1",
                status = ControlStatus.Fail,
                Findings = new List<Finding> { new Finding { RuleId = "AC-01", severity = FindingSeverity.Critical } }
            };

            control.Validate();
        }

        /// <summary>
        /// A control correctly marked as needing human evidence, with a checklist of what to collect, is validated and
        /// must pass. This confirms the manual-review path works end to end, so teams relying on human sign-off are not
        /// forced to mislabel their work just to produce a file.
        /// </summary>
        [Fact]
        public void ControlValidate_NeedsHumanEvidenceWithChecklist_DoesNotThrow()
        {
            ControlResult control = new ControlResult
            {
                ControlId = "CC6.1",
                status = ControlStatus.NeedsHumanEvidence,
                HumanEvidenceChecklist = new List<string> { "Signed access review" }
            };

            control.Validate();
        }

        /// <summary>
        /// An otherwise complete run is given the empty Unknown framework and validated, and the error must say the run
        /// has no framework. A report that never states which standard it covers is unreadable as an audit record, and
        /// the failure also stops anyone from later assuming it meant whichever standard suits them.
        /// </summary>
        [Fact]
        public void RunValidate_UnknownFramework_Throws()
        {
            ComplianceRun run = ValidRun();
            run.framework = ComplianceFramework.Unknown;

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => run.Validate());

            Assert.Equal("The run has no framework.", exception.Message);
        }

        /// <summary>
        /// A valid run has its timestamps swapped so it finishes an hour before it began, and validation is expected to
        /// reject it as finishing before it starts. An impossible time window means the record cannot be trusted to say
        /// when the checks were actually performed, which is precisely the fact an auditor relies on.
        /// </summary>
        [Fact]
        public void RunValidate_FinishesBeforeStart_Throws()
        {
            ComplianceRun run = ValidRun();
            run.startedAt = new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
            run.finishedAt = new DateTimeOffset(2026, 12, 7, 11, 0, 0, TimeSpan.Zero);

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => run.Validate());

            Assert.Equal("The run finishes before it starts.", exception.Message);
        }

        /// <summary>
        /// A control that contradicts itself is added to a run whose own fields are all fine, and validating the run
        /// must fail with the offending control's own message rather than a generic one. This shows that run-level
        /// checks descend into every control, so no bad entry can ride into the final report merely because the header
        /// fields looked correct.
        /// </summary>
        [Fact]
        public void RunValidate_BadControl_ThrowsControlMessage()
        {
            ComplianceRun run = ValidRun();
            run.Controls.Add(new ControlResult
            {
                ControlId = "A1.2",
                status = ControlStatus.Pass,
                Findings = new List<Finding> { new Finding { RuleId = "AC-02" } }
            });

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => run.Validate());

            Assert.Equal("Control A1.2 is Pass but has findings.", exception.Message);
        }

        /// <summary>
        /// Four controls covering passed, failed and awaiting-human-evidence outcomes are tallied by status, and each
        /// count must be exact, including zero for a status no control uses. These numbers become the summary totals a
        /// reader trusts at a glance; a miscount would misstate how much of the audit actually passed.
        /// </summary>
        [Fact]
        public void CountWithStatus_CountsEachStatus()
        {
            ComplianceRun run = ValidRun();
            run.Controls.Add(new ControlResult { ControlId = "C1", status = ControlStatus.Pass });
            run.Controls.Add(new ControlResult { ControlId = "C2", status = ControlStatus.Pass });
            run.Controls.Add(new ControlResult { ControlId = "C3", status = ControlStatus.Fail });
            run.Controls.Add(new ControlResult
            {
                ControlId = "C4",
                status = ControlStatus.NeedsHumanEvidence,
                HumanEvidenceChecklist = new List<string> { "Policy" }
            });

            Assert.Equal(2, run.CountWithStatus(ControlStatus.Pass));
            Assert.Equal(1, run.CountWithStatus(ControlStatus.Fail));
            Assert.Equal(1, run.CountWithStatus(ControlStatus.NeedsHumanEvidence));
            Assert.Equal(0, run.CountWithStatus(ControlStatus.Partial));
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
