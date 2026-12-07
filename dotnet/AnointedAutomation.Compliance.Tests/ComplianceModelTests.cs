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
        [Fact]
        /// <summary>
        /// Verifies that value 0 of ControlStatus is Unknown.
        /// </summary>
        public void ControlStatus_ValueZero_IsUnknown()
        {
            Assert.Equal("Unknown", Enum.GetName(typeof(ControlStatus), 0));
        }

        [Fact]
        /// <summary>
        /// Verifies that value 0 of FindingSeverity is Unknown.
        /// </summary>
        public void FindingSeverity_ValueZero_IsUnknown()
        {
            Assert.Equal("Unknown", Enum.GetName(typeof(FindingSeverity), 0));
        }

        [Fact]
        /// <summary>
        /// Verifies that value 0 of ComplianceFramework is Unknown.
        /// </summary>
        public void ComplianceFramework_ValueZero_IsUnknown()
        {
            Assert.Equal("Unknown", Enum.GetName(typeof(ComplianceFramework), 0));
        }

        [Fact]
        /// <summary>
        /// Verifies that a pass with findings is rejected.
        /// </summary>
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

        [Fact]
        /// <summary>
        /// Verifies that a pass with a human evidence checklist is rejected.
        /// </summary>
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

        [Fact]
        /// <summary>
        /// Verifies that NeedsHumanEvidence without a checklist is rejected.
        /// </summary>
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

        [Fact]
        /// <summary>
        /// Verifies that a control with an unknown status is rejected.
        /// </summary>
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

        [Fact]
        /// <summary>
        /// Verifies that a control without an id is rejected before anything else.
        /// </summary>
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

        [Fact]
        /// <summary>
        /// Verifies that a clean pass validates.
        /// </summary>
        public void ControlValidate_CleanPass_DoesNotThrow()
        {
            ControlResult control = new ControlResult
            {
                ControlId = "CC6.1",
                status = ControlStatus.Pass
            };

            control.Validate();
        }

        [Fact]
        /// <summary>
        /// Verifies that a fail with a finding validates.
        /// </summary>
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

        [Fact]
        /// <summary>
        /// Verifies that NeedsHumanEvidence with a checklist validates.
        /// </summary>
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

        [Fact]
        /// <summary>
        /// Verifies that a run without a framework is rejected.
        /// </summary>
        public void RunValidate_UnknownFramework_Throws()
        {
            ComplianceRun run = ValidRun();
            run.framework = ComplianceFramework.Unknown;

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => run.Validate());

            Assert.Equal("The run has no framework.", exception.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that a run that finishes before it starts is rejected.
        /// </summary>
        public void RunValidate_FinishesBeforeStart_Throws()
        {
            ComplianceRun run = ValidRun();
            run.startedAt = new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
            run.finishedAt = new DateTimeOffset(2026, 12, 7, 11, 0, 0, TimeSpan.Zero);

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => run.Validate());

            Assert.Equal("The run finishes before it starts.", exception.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that a run validates its controls and reports the bad control's message.
        /// </summary>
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

        [Fact]
        /// <summary>
        /// Verifies that CountWithStatus counts each status exactly.
        /// </summary>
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
