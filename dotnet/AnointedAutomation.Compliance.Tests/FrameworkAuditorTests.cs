// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Audits the shared framework fixtures end to end: every known gap in the gap fixture must be flagged by SOC 2,
    /// ISO 27001 and HIPAA, the clean fixture must contain no failing control, and a document control must never pass.
    /// </summary>
    public class FrameworkAuditorTests
    {

        /// <summary>
        /// The clean fixture has no failing control in any framework. This is the false-positive guard: a service with
        /// authentication, encryption, an audit trail, a backup, a complete inventory, a scheduled deletion and a
        /// scanned dependency set must be allowed through.
        /// </summary>
        /// <param name="framework">The framework to audit.</param>
        [Theory]
        [InlineData("soc2")]
        [InlineData("iso27001")]
        [InlineData("hipaa")]
        public void Audit_Clean_HasNoFailures(string framework)
        {
            ComplianceRun run = Audit(framework, "clean");

            Assert.Equal(0, run.CountWithStatus(ControlStatus.Fail));
            foreach (ControlResult control in run.Controls)
            {
                Assert.NotEqual(ControlStatus.Fail, control.status);
                if (control.status == ControlStatus.Pass)
                {
                    Assert.Empty(control.Findings);
                    Assert.Empty(control.HumanEvidenceChecklist);
                }
            }
        }

        /// <summary>
        /// The clean fixture passes every automated control of every framework, which proves the shared collectors
        /// accept the documented compliant patterns instead of only failing the gap fixture.
        /// </summary>
        /// <param name="framework">The framework to audit.</param>
        /// <param name="controlId">The automated control that must pass.</param>
        [Theory]
        [InlineData("soc2", "SOC2-CC6-ACCESS-CONTROL")]
        [InlineData("soc2", "SOC2-CC6-MFA")]
        [InlineData("soc2", "SOC2-CC6-LEAST-PRIVILEGE")]
        [InlineData("soc2", "SOC2-CC6-SECRETS")]
        [InlineData("soc2", "SOC2-CC6-ENCRYPTION-AT-REST")]
        [InlineData("soc2", "SOC2-CC6-ENCRYPTION-IN-TRANSIT")]
        [InlineData("soc2", "SOC2-CC7-AUDIT-LOGGING")]
        [InlineData("soc2", "SOC2-CC7-ERROR-LOGGING")]
        [InlineData("soc2", "SOC2-CC7-ALERTING")]
        [InlineData("soc2", "SOC2-CC8-CI")]
        [InlineData("soc2", "SOC2-CC8-CODE-REVIEW")]
        [InlineData("soc2", "SOC2-A1-BACKUPS")]
        [InlineData("soc2", "SOC2-A1-HEALTH-CHECKS")]
        [InlineData("soc2", "SOC2-C1-DATA-INVENTORY")]
        [InlineData("soc2", "SOC2-C1-KEY-ROTATION")]
        [InlineData("soc2", "SOC2-CC9-VENDOR-INVENTORY")]
        [InlineData("soc2", "SOC2-P4-RETENTION")]
        [InlineData("soc2", "SOC2-CC7-DEPENDENCY-VULNERABILITIES")]
        [InlineData("iso27001", "ISO27001-A.5.9-ASSET-INVENTORY")]
        [InlineData("iso27001", "ISO27001-A.5.12-CLASSIFICATION")]
        [InlineData("iso27001", "ISO27001-A.5.15-ACCESS-CONTROL")]
        [InlineData("iso27001", "ISO27001-A.5.17-AUTHENTICATION")]
        [InlineData("iso27001", "ISO27001-A.8.2-PRIVILEGED-ACCESS")]
        [InlineData("iso27001", "ISO27001-A.8.5-SECURE-AUTHENTICATION")]
        [InlineData("iso27001", "ISO27001-A.8.9-CONFIGURATION-MANAGEMENT")]
        [InlineData("iso27001", "ISO27001-A.8.12-DATA-LEAKAGE-PREVENTION")]
        [InlineData("iso27001", "ISO27001-A.8.24-ENCRYPTION-AT-REST")]
        [InlineData("iso27001", "ISO27001-A.8.24-ENCRYPTION-IN-TRANSIT")]
        [InlineData("iso27001", "ISO27001-A.8.15-LOGGING")]
        [InlineData("iso27001", "ISO27001-A.8.25-SECURE-DEVELOPMENT")]
        [InlineData("iso27001", "ISO27001-A.8.26-SECURITY-REQUIREMENTS")]
        [InlineData("iso27001", "ISO27001-A.8.28-SECURE-CODING")]
        [InlineData("iso27001", "ISO27001-A.8.29-SECURITY-TESTING")]
        [InlineData("iso27001", "ISO27001-A.8.32-CHANGE-MANAGEMENT")]
        [InlineData("iso27001", "ISO27001-A.8.13-BACKUP")]
        [InlineData("iso27001", "ISO27001-A.8.8-DEPENDENCY-VULNERABILITIES")]
        [InlineData("iso27001", "ISO27001-A.8.10-INFORMATION-DELETION")]
        [InlineData("iso27001", "ISO27001-A.5.34-PRIVACY")]
        [InlineData("hipaa", "HIPAA-164.312(a)(1)-ACCESS-CONTROL")]
        [InlineData("hipaa", "HIPAA-164.312(a)(2)(iv)-ENCRYPTION-AT-REST")]
        [InlineData("hipaa", "HIPAA-164.312(e)(1)-ENCRYPTION-IN-TRANSIT")]
        [InlineData("hipaa", "HIPAA-164.312(b)-AUDIT-CONTROLS")]
        [InlineData("hipaa", "HIPAA-164.308(a)(7)-BACKUP")]
        [InlineData("hipaa", "HIPAA-PHI-DATA-INVENTORY")]
        [InlineData("hipaa", "HIPAA-164.530(j)-RETENTION")]
        [InlineData("hipaa", "HIPAA-164.308(a)(5)(ii)(B)-MALWARE-PROTECTION")]
        [InlineData("hipaa", "HIPAA-164.312(a)(2)(i)-UNIQUE-USER-IDS")]
        [InlineData("hipaa", "HIPAA-164.312(d)-PERSON-AUTHENTICATION")]
        [InlineData("hipaa", "HIPAA-164.312(c)(1)-INTEGRITY")]
        [InlineData("hipaa", "HIPAA-164.312(a)(2)(iii)-AUTOMATIC-LOGOFF")]
        [InlineData("hipaa", "HIPAA-164.312(b)-PHI-IN-LOGS")]
        [InlineData("hipaa", "HIPAA-PHI-SCHEMAS")]
        [InlineData("hipaa", "HIPAA-164.502(b)-MINIMUM-NECESSARY")]
        public void Audit_Clean_PassesAutomatedControls(string framework, string controlId)
        {
            Assert.Equal(ControlStatus.Pass, FindControl(Audit(framework, "clean"), controlId).status);
        }

        /// <summary>
        /// A checkout with no backup configuration reports the backup control as needing a person, never as a pass,
        /// because managed backups live outside the repository and a restore test cannot be proven from code.
        /// </summary>
        /// <param name="framework">The framework to audit.</param>
        /// <param name="controlId">The backup control.</param>
        [Theory]
        [InlineData("soc2", "SOC2-A1-BACKUPS")]
        [InlineData("iso27001", "ISO27001-A.8.13-BACKUP")]
        [InlineData("hipaa", "HIPAA-164.308(a)(7)-BACKUP")]
        public void Audit_Gaps_BackupNeedsHumanEvidence(string framework, string controlId)
        {
            ControlResult control = FindControl(Audit(framework, "gaps"), controlId);

            Assert.Equal(ControlStatus.NeedsHumanEvidence, control.status);
            Assert.NotEmpty(control.HumanEvidenceChecklist);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Findings must be actionable: each carries the control id as its rule id, a repository relative file, a one
        /// based line and the catalog remediation. A bare message would leave the owner to find the problem themselves.
        /// </summary>
        /// <param name="framework">The framework to audit.</param>
        /// <param name="controlId">The control whose findings must carry a location.</param>
        [Theory]
        [InlineData("soc2", "SOC2-CC6-SECRETS")]
        [InlineData("soc2", "SOC2-CC6-ENCRYPTION-IN-TRANSIT")]
        [InlineData("soc2", "SOC2-CC6-LEAST-PRIVILEGE")]
        [InlineData("soc2", "SOC2-CC7-AUDIT-LOGGING")]
        [InlineData("soc2", "SOC2-CC7-ERROR-LOGGING")]
        [InlineData("soc2", "SOC2-CC7-ALERTING")]
        [InlineData("soc2", "SOC2-CC8-CI")]
        [InlineData("soc2", "SOC2-CC8-CODE-REVIEW")]
        [InlineData("soc2", "SOC2-A1-HEALTH-CHECKS")]
        [InlineData("soc2", "SOC2-C1-KEY-ROTATION")]
        [InlineData("iso27001", "ISO27001-A.5.15-ACCESS-CONTROL")]
        [InlineData("iso27001", "ISO27001-A.8.2-PRIVILEGED-ACCESS")]
        [InlineData("iso27001", "ISO27001-A.8.5-SECURE-AUTHENTICATION")]
        [InlineData("iso27001", "ISO27001-A.8.9-CONFIGURATION-MANAGEMENT")]
        [InlineData("iso27001", "ISO27001-A.8.12-DATA-LEAKAGE-PREVENTION")]
        [InlineData("iso27001", "ISO27001-A.8.24-ENCRYPTION-IN-TRANSIT")]
        [InlineData("iso27001", "ISO27001-A.8.26-SECURITY-REQUIREMENTS")]
        [InlineData("iso27001", "ISO27001-A.8.28-SECURE-CODING")]
        [InlineData("hipaa", "HIPAA-164.312(a)(1)-ACCESS-CONTROL")]
        [InlineData("hipaa", "HIPAA-PHI-DATA-INVENTORY")]
        [InlineData("hipaa", "HIPAA-164.312(a)(2)(i)-UNIQUE-USER-IDS")]
        [InlineData("hipaa", "HIPAA-164.312(d)-PERSON-AUTHENTICATION")]
        [InlineData("hipaa", "HIPAA-164.312(c)(1)-INTEGRITY")]
        [InlineData("hipaa", "HIPAA-164.312(a)(2)(iii)-AUTOMATIC-LOGOFF")]
        [InlineData("hipaa", "HIPAA-164.312(b)-PHI-IN-LOGS")]
        [InlineData("hipaa", "HIPAA-PHI-SCHEMAS")]
        [InlineData("hipaa", "HIPAA-164.502(b)-MINIMUM-NECESSARY")]
        public void Audit_Gaps_FindingsCarryLocationAndRemediation(string framework, string controlId)
        {
            ControlResult control = FindControl(Audit(framework, "gaps"), controlId);

            Assert.NotEmpty(control.Findings);
            foreach (Finding finding in control.Findings)
            {
                Assert.Equal(controlId, finding.RuleId);
                Assert.False(string.IsNullOrWhiteSpace(finding.FilePath));
                Assert.True(finding.line > 0);
                Assert.False(string.IsNullOrWhiteSpace(finding.Remediation));
            }
        }
        /// <summary>
        /// The gap fixture has a hardcoded credential, an unguarded endpoint with no role check, an unencrypted data
        /// store, a plaintext endpoint, a catch that swallows its exception, no audit trail, no alert route, no CI, no
        /// code review, no health endpoint, no key rotation, no inventory, no retention deletion and a vulnerable
        /// dependency. Each framework's corresponding control must come back as Fail with at least one finding, so a
        /// service with those gaps cannot look ready in any framework.
        /// </summary>
        /// <param name="framework">The framework to audit.</param>
        /// <param name="controlId">The control that must fail.</param>
        [Theory]
        [InlineData("soc2", "SOC2-CC6-ACCESS-CONTROL")]
        [InlineData("soc2", "SOC2-CC6-SECRETS")]
        [InlineData("soc2", "SOC2-CC6-ENCRYPTION-AT-REST")]
        [InlineData("soc2", "SOC2-CC6-ENCRYPTION-IN-TRANSIT")]
        [InlineData("soc2", "SOC2-CC6-LEAST-PRIVILEGE")]
        [InlineData("soc2", "SOC2-CC7-AUDIT-LOGGING")]
        [InlineData("soc2", "SOC2-CC7-ERROR-LOGGING")]
        [InlineData("soc2", "SOC2-CC7-ALERTING")]
        [InlineData("soc2", "SOC2-CC8-CI")]
        [InlineData("soc2", "SOC2-CC8-CODE-REVIEW")]
        [InlineData("soc2", "SOC2-A1-HEALTH-CHECKS")]
        [InlineData("soc2", "SOC2-C1-DATA-INVENTORY")]
        [InlineData("soc2", "SOC2-C1-KEY-ROTATION")]
        [InlineData("soc2", "SOC2-P4-RETENTION")]
        [InlineData("soc2", "SOC2-CC7-DEPENDENCY-VULNERABILITIES")]
        [InlineData("iso27001", "ISO27001-A.5.15-ACCESS-CONTROL")]
        [InlineData("iso27001", "ISO27001-A.5.17-AUTHENTICATION")]
        [InlineData("iso27001", "ISO27001-A.8.2-PRIVILEGED-ACCESS")]
        [InlineData("iso27001", "ISO27001-A.8.5-SECURE-AUTHENTICATION")]
        [InlineData("iso27001", "ISO27001-A.8.9-CONFIGURATION-MANAGEMENT")]
        [InlineData("iso27001", "ISO27001-A.8.12-DATA-LEAKAGE-PREVENTION")]
        [InlineData("iso27001", "ISO27001-A.8.24-ENCRYPTION-AT-REST")]
        [InlineData("iso27001", "ISO27001-A.8.24-ENCRYPTION-IN-TRANSIT")]
        [InlineData("iso27001", "ISO27001-A.8.15-LOGGING")]
        [InlineData("iso27001", "ISO27001-A.8.8-DEPENDENCY-VULNERABILITIES")]
        [InlineData("iso27001", "ISO27001-A.8.10-INFORMATION-DELETION")]
        [InlineData("iso27001", "ISO27001-A.5.34-PRIVACY")]
        [InlineData("iso27001", "ISO27001-A.8.25-SECURE-DEVELOPMENT")]
        [InlineData("iso27001", "ISO27001-A.8.26-SECURITY-REQUIREMENTS")]
        [InlineData("iso27001", "ISO27001-A.8.28-SECURE-CODING")]
        [InlineData("iso27001", "ISO27001-A.8.29-SECURITY-TESTING")]
        [InlineData("iso27001", "ISO27001-A.8.32-CHANGE-MANAGEMENT")]
        [InlineData("hipaa", "HIPAA-164.312(a)(1)-ACCESS-CONTROL")]
        [InlineData("hipaa", "HIPAA-164.312(a)(2)(iv)-ENCRYPTION-AT-REST")]
        [InlineData("hipaa", "HIPAA-164.312(e)(1)-ENCRYPTION-IN-TRANSIT")]
        [InlineData("hipaa", "HIPAA-164.312(b)-AUDIT-CONTROLS")]
        [InlineData("hipaa", "HIPAA-PHI-DATA-INVENTORY")]
        [InlineData("hipaa", "HIPAA-164.530(j)-RETENTION")]
        [InlineData("hipaa", "HIPAA-164.308(a)(5)(ii)(B)-MALWARE-PROTECTION")]
        [InlineData("hipaa", "HIPAA-164.312(a)(2)(i)-UNIQUE-USER-IDS")]
        [InlineData("hipaa", "HIPAA-164.312(d)-PERSON-AUTHENTICATION")]
        [InlineData("hipaa", "HIPAA-164.312(c)(1)-INTEGRITY")]
        [InlineData("hipaa", "HIPAA-164.312(a)(2)(iii)-AUTOMATIC-LOGOFF")]
        [InlineData("hipaa", "HIPAA-164.312(b)-PHI-IN-LOGS")]
        [InlineData("hipaa", "HIPAA-PHI-SCHEMAS")]
        [InlineData("hipaa", "HIPAA-164.502(b)-MINIMUM-NECESSARY")]
        public void Audit_Gaps_FlagsEachAutomatedGap(string framework, string controlId)
        {
            ComplianceRun run = Audit(framework, "gaps");

            ControlResult control = FindControl(run, controlId);

            Assert.Equal(ControlStatus.Fail, control.status);
            Assert.NotEmpty(control.Findings);
        }

        /// <summary>
        /// Every control the catalog marks as needing human evidence reports exactly that, with a non-empty checklist
        /// and no findings. A policy, a training record, a risk analysis or a contract can never be proven by code, so a
        /// run must never turn one into a pass.
        /// </summary>
        /// <param name="framework">The framework to audit.</param>
        [Theory]
        [InlineData("soc2")]
        [InlineData("iso27001")]
        [InlineData("hipaa")]
        public void Audit_Gaps_MarksDocumentControlsAsHumanEvidence(string framework)
        {
            ComplianceRun run = Audit(framework, "gaps");

            foreach (FrameworkControlDefinition definition in Catalog(framework))
            {
                if (!definition.NeedsHumanEvidence)
                {
                    continue;
                }

                ControlResult control = FindControl(run, definition.Id);
                Assert.Equal(ControlStatus.NeedsHumanEvidence, control.status);
                Assert.NotEmpty(control.HumanEvidenceChecklist);
                Assert.Empty(control.Findings);
            }
        }

        /// <summary>
        /// Every auditor refuses a missing context, a missing tool version and a blank tool version before reading any
        /// file, naming the bad input, so an audit cannot be attributed to no tool or started from no path.
        /// </summary>
        [Fact]
        public void Audit_MissingInputs_AreRefused()
        {
            CollectorContext context = new CollectorContext(Path.GetTempPath());

            foreach (string framework in new[] { "soc2", "iso27001", "hipaa" })
            {
                Assert.Equal("context", Assert.Throws<ArgumentNullException>(
                    () => AuditNullContext(framework, "1.0.0")).ParamName);
                Assert.Equal("toolVersion", Assert.Throws<ArgumentNullException>(
                    () => Audit(framework, context, NullArgument.Of<string>())).ParamName);
                Assert.Equal("toolVersion", Assert.Throws<ArgumentOutOfRangeException>(
                    () => Audit(framework, context, "  ")).ParamName);
            }
        }

        /// <summary>
        /// The run carries its framework, a stable id, the tool version, the readiness disclaimer and exactly one
        /// control per catalog entry, and it survives a JSON round trip. A run that loses any of these cannot be filed
        /// as an audit record or compared with an earlier one.
        /// </summary>
        /// <param name="framework">The framework to audit.</param>
        [Theory]
        [InlineData("soc2")]
        [InlineData("iso27001")]
        [InlineData("hipaa")]
        public void Audit_RunCarriesFrameworkAndCatalog(string framework)
        {
            ComplianceRun run = Audit(framework, "clean");

            Assert.Equal(Framework(framework), run.framework);
            Assert.Equal(framework, run.Id);
            Assert.Equal("1.0.0", run.ToolVersion);
            Assert.Equal(ComplianceRun.DisclaimerText, run.Disclaimer);
            Assert.Equal(Catalog(framework).Count, run.Controls.Count);

            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ControlResult control in run.Controls)
            {
                Assert.True(ids.Add(control.ControlId), "Control " + control.ControlId + " appears twice.");
            }

            ComplianceRun roundTripped = ComplianceJson.Deserialize(ComplianceJson.Serialize(run));
            Assert.Equal(run.Controls.Count, roundTripped.Controls.Count);
            Assert.Equal(Framework(framework), roundTripped.framework);
        }

        /// <summary>
        /// Audits one fixture directory with one framework.
        /// </summary>
        /// <param name="framework">The framework name.</param>
        /// <param name="fixture">The fixture directory name.</param>
        /// <returns>The run.</returns>
        private static ComplianceRun Audit(string framework, string fixture)
        {
            string root = Path.Combine(AppContext.BaseDirectory, "Fixtures", "frameworks", fixture);
            Assert.True(Directory.Exists(root), "The fixture is missing: " + root);
            return Audit(framework, new CollectorContext(root), "1.0.0");
        }

        /// <summary>
        /// Audits one context with one framework.
        /// </summary>
        /// <param name="framework">The framework name.</param>
        /// <param name="context">The checkout.</param>
        /// <param name="toolVersion">The tool version.</param>
        /// <returns>The run.</returns>
        private static ComplianceRun Audit(string framework, CollectorContext context, string toolVersion)
        {
            switch (framework)
            {
                case "soc2":
                    return Soc2Auditor.Audit(context, toolVersion);
                case "iso27001":
                    return Iso27001Auditor.Audit(context, toolVersion);
                case "hipaa":
                    return HipaaAuditor.Audit(context, toolVersion);
                default:
                    throw new ArgumentOutOfRangeException(nameof(framework), framework, "Unknown framework.");
            }
        }

        /// <summary>
        /// Calls one auditor with a null context.
        /// </summary>
        /// <param name="framework">The framework to audit.</param>
        /// <param name="toolVersion">The tool version.</param>
        /// <returns>The run, which is never produced.</returns>
        private static ComplianceRun AuditNullContext(string framework, string toolVersion)
        {
            return Audit(framework, NullArgument.Of<CollectorContext>(), toolVersion);
        }

        /// <summary>
        /// Gets the catalog for a framework.
        /// </summary>
        /// <param name="framework">The framework name.</param>
        /// <returns>The catalog.</returns>
        private static IReadOnlyList<FrameworkControlDefinition> Catalog(string framework)
        {
            switch (framework)
            {
                case "soc2":
                    return Soc2ControlCatalog.All;
                case "iso27001":
                    return Iso27001ControlCatalog.All;
                case "hipaa":
                    return HipaaControlCatalog.All;
                default:
                    throw new ArgumentOutOfRangeException(nameof(framework), framework, "Unknown framework.");
            }
        }

        /// <summary>
        /// Finds one control in a run by id.
        /// </summary>
        /// <param name="run">The run to search.</param>
        /// <param name="controlId">The id to find.</param>
        /// <returns>The control.</returns>
        private static ControlResult FindControl(ComplianceRun run, string controlId)
        {
            foreach (ControlResult control in run.Controls)
            {
                if (string.Equals(control.ControlId, controlId, StringComparison.Ordinal))
                {
                    return control;
                }
            }

            throw new InvalidOperationException("The run has no control " + controlId + ".");
        }

        /// <summary>
        /// Gets the framework enum value.
        /// </summary>
        /// <param name="framework">The framework name.</param>
        /// <returns>The enum value.</returns>
        private static ComplianceFramework Framework(string framework)
        {
            switch (framework)
            {
                case "soc2":
                    return ComplianceFramework.Soc2;
                case "iso27001":
                    return ComplianceFramework.Iso27001;
                case "hipaa":
                    return ComplianceFramework.Hipaa;
                default:
                    throw new ArgumentOutOfRangeException(nameof(framework), framework, "Unknown framework.");
            }
        }
    }
}
