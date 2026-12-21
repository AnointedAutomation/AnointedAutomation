// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Audits the GDPR fixtures end to end: every known gap in the gap fixture must be flagged, the clean fixture must
    /// contain no failing control, and the controls that need a document must never report a pass.
    /// </summary>
    public sealed class GdprAuditorTests : IDisposable
    {
        /// <summary>
        /// The throwaway roots this test class creates, removed when the class is disposed.
        /// </summary>
        private readonly List<string> TempRoots = new List<string>();

        /// <summary>
        /// The clean fixture must contain no failing control. This is the false-positive guard: a service with a complete
        /// inventory, every right, a scheduled retention job, pseudonymised logs, a recorded transfer mechanism, a breach
        /// hook and privacy-by-default flags must be allowed through, with the documents left as human evidence rather
        /// than invented failures.
        /// </summary>
        [Fact]
        public void Audit_Clean_HasNoFailures()
        {
            ComplianceRun run = AuditFixture("clean");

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
        /// The clean fixture passes every automated control that code can prove and keeps the privacy notice and the
        /// four documents as human evidence. This proves the notice check does not treat a found file as a finished
        /// review, and that the automated checks accept the documented compliant patterns.
        /// </summary>
        [Fact]
        public void Audit_Clean_PassesAutomatedControlsAndKeepsDocumentsAsHumanEvidence()
        {
            ComplianceRun run = AuditFixture("clean");

            foreach (string controlId in new[]
            {
                "GDPR-DATA-INVENTORY", "GDPR-LAWFUL-BASIS", "GDPR-DSR-ACCESS", "GDPR-DSR-RECTIFICATION",
                "GDPR-DSR-ERASURE", "GDPR-DSR-PORTABILITY", "GDPR-DSR-OBJECTION", "GDPR-RETENTION-JOBS",
                "GDPR-LOG-PII", "GDPR-TRANSFERS", "GDPR-BREACH-NOTIFICATION", "GDPR-PRIVACY-BY-DEFAULT"
            })
            {
                Assert.Equal(ControlStatus.Pass, FindControl(run, controlId).status);
            }

            Assert.Equal(ControlStatus.NeedsHumanEvidence, FindControl(run, "GDPR-PRIVACY-NOTICE").status);
            Assert.Equal(ControlStatus.NeedsHumanEvidence, FindControl(run, "GDPR-ROPA").status);
            Assert.Equal(ControlStatus.NeedsHumanEvidence, FindControl(run, "GDPR-PROCESSOR-DPA").status);
            Assert.Equal(ControlStatus.NeedsHumanEvidence, FindControl(run, "GDPR-DPIA").status);
            Assert.Equal(ControlStatus.NeedsHumanEvidence, FindControl(run, "GDPR-DPO").status);
        }

        /// <summary>
        /// Findings must be actionable: each carries the control id as its rule id, a repository relative file, a one
        /// based line and the catalog remediation. A bare message would leave the owner to find the problem themselves.
        /// </summary>
        [Fact]
        public void Audit_Gaps_FindingsCarryLocationAndRemediation()
        {
            ComplianceRun run = AuditFixture("gaps");

            foreach (string controlId in new[] { "GDPR-LOG-PII", "GDPR-TRANSFERS", "GDPR-PRIVACY-BY-DEFAULT", "GDPR-DATA-INVENTORY" })
            {
                ControlResult control = FindControl(run, controlId);
                Assert.NotEmpty(control.Findings);
                foreach (Finding finding in control.Findings)
                {
                    Assert.Equal(controlId, finding.RuleId);
                    Assert.False(string.IsNullOrWhiteSpace(finding.FilePath));
                    Assert.True(finding.line > 0);
                    Assert.False(string.IsNullOrWhiteSpace(finding.Remediation));
                }
            }
        }

        /// <summary>
        /// The gap fixture is audited control by control. Each deliberately planted gap must come back as a failing
        /// control with at least one finding, so a service that keeps an incomplete inventory, misses a data-subject
        /// right, never deletes expired data, logs raw personal data, calls unrecorded processors, has no breach hook,
        /// defaults privacy settings on and publishes no notice cannot look ready.
        /// </summary>
        /// <param name="controlId">The control that must fail.</param>
        [Theory]
        [InlineData("GDPR-DATA-INVENTORY")]
        [InlineData("GDPR-LAWFUL-BASIS")]
        [InlineData("GDPR-DSR-ACCESS")]
        [InlineData("GDPR-DSR-RECTIFICATION")]
        [InlineData("GDPR-DSR-ERASURE")]
        [InlineData("GDPR-DSR-PORTABILITY")]
        [InlineData("GDPR-DSR-OBJECTION")]
        [InlineData("GDPR-RETENTION-JOBS")]
        [InlineData("GDPR-LOG-PII")]
        [InlineData("GDPR-TRANSFERS")]
        [InlineData("GDPR-BREACH-NOTIFICATION")]
        [InlineData("GDPR-PRIVACY-BY-DEFAULT")]
        [InlineData("GDPR-PRIVACY-NOTICE")]
        public void Audit_Gaps_FlagsEachKnownGap(string controlId)
        {
            ComplianceRun run = AuditFixture("gaps");

            ControlResult control = FindControl(run, controlId);

            Assert.Equal(ControlStatus.Fail, control.status);
            Assert.NotEmpty(control.Findings);
            Assert.Equal(0, run.CountWithStatus(ControlStatus.Pass));
        }

        /// <summary>
        /// The four documents code cannot prove are reported as human evidence with a checklist, never as a pass. The
        /// processor control must also name the processors the gap fixture calls, so the checklist asks for the right
        /// agreements instead of a generic one.
        /// </summary>
        [Fact]
        public void Audit_Gaps_MarksDocumentControlsAsHumanEvidence()
        {
            ComplianceRun run = AuditFixture("gaps");

            foreach (string controlId in new[] { "GDPR-ROPA", "GDPR-PROCESSOR-DPA", "GDPR-DPIA", "GDPR-DPO" })
            {
                ControlResult control = FindControl(run, controlId);
                Assert.Equal(ControlStatus.NeedsHumanEvidence, control.status);
                Assert.NotEmpty(control.HumanEvidenceChecklist);
                Assert.Empty(control.Findings);
            }

            ControlResult dpa = FindControl(run, "GDPR-PROCESSOR-DPA");
            Assert.Contains(dpa.Evidence, item => string.Equals(item.Kind, "processor", StringComparison.Ordinal) && item.Description.Contains("api.sendgrid.com", StringComparison.Ordinal));
            Assert.Contains(dpa.HumanEvidenceChecklist, item => item.Contains("api.stripe.com", StringComparison.Ordinal));
        }

        /// <summary>
        /// The same package manifest does not excuse a checkout that ships a deployment artifact: a service with no breach
        /// hook still fails, so the library scope can never hide a missing notification path in code that is deployed.
        /// </summary>
        [Fact]
        public void Audit_HostedServiceWithoutBreachHook_Fails()
        {
            string root = NewTempRoot();
            Write(root, "package.json", "{ \"name\": \"example-service\" }\n");
            Write(root, "Dockerfile", "FROM mcr.microsoft.com/dotnet/aspnet:10.0\n");
            Write(root, "src/Models.cs", "public class Customer { public string Email { get; set; } }\n");

            ControlResult breach = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-BREACH-NOTIFICATION");

            Assert.Equal(ControlStatus.Fail, breach.status);
            Assert.NotEmpty(breach.Findings);
        }

        /// <summary>
        /// A Kubernetes workload manifest deploys a service even when the checkout carries no Dockerfile and no platform
        /// file, so the library scope reads the manifest content: the control still fails without a breach hook.
        /// </summary>
        [Fact]
        public void Audit_KubernetesWorkloadWithoutBreachHook_Fails()
        {
            string root = NewTempRoot();
            Write(root, "src/Api.csproj", "<Project Sdk=\"Microsoft.NET.Sdk.Web\"></Project>\n");
            Write(root, "deploy/api.yaml", "apiVersion: apps/v1\nkind: Deployment\nmetadata:\n  name: api\n");
            Write(root, "src/Models.cs", "public class Customer { public string Email { get; set; } }\n");

            ControlResult breach = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-BREACH-NOTIFICATION");

            Assert.Equal(ControlStatus.Fail, breach.status);
            Assert.NotEmpty(breach.Findings);
        }

        /// <summary>
        /// A consent-based inventory entry fails the lawful-basis control until a consent record with a policy version
        /// and a timestamp exists. This proves the check links the declared basis to the evidence rather than accepting
        /// the word "consent" on its own.
        /// </summary>
        [Fact]
        public void Audit_LawfulBasis_RequiresConsentCaptureForConsentEntries()
        {
            string missingRoot = NewTempRoot();
            Write(missingRoot, "docs/gdpr/data-inventory.yaml", "personalData:\n  - field: email\n    purpose: marketing\n    retention: 12 months\n    lawfulBasis: consent\n");
            Write(missingRoot, "src/Models.cs", "public class Customer { public string Email { get; set; } }\n");

            string capturedRoot = NewTempRoot();
            Write(capturedRoot, "docs/gdpr/data-inventory.yaml", "personalData:\n  - field: email\n    purpose: marketing\n    retention: 12 months\n    lawfulBasis: consent\n");
            Write(capturedRoot, "src/Models.cs", "public class Customer { public string Email { get; set; } }\n");
            Write(capturedRoot, "src/ConsentRecord.cs", "public class ConsentRecord { public string Email { get; set; } public string PolicyVersion { get; set; } public System.DateTimeOffset GrantedAt { get; set; } }\n");

            Assert.Equal(ControlStatus.Fail, FindControl(GdprAuditor.Audit(new CollectorContext(missingRoot), "1.0.0"), "GDPR-LAWFUL-BASIS").status);
            Assert.Equal(ControlStatus.Pass, FindControl(GdprAuditor.Audit(new CollectorContext(capturedRoot), "1.0.0"), "GDPR-LAWFUL-BASIS").status);
        }

        /// <summary>
        /// A checkout that publishes a package and ships no deployment artifact is a library, so it runs no service of its
        /// own and the Article 33 notification duty belongs to the organisation that operates one. The control is not
        /// applicable with the reason in evidence, instead of failing a duty a library can never discharge.
        /// </summary>
        [Fact]
        public void Audit_LibraryCheckout_MarksBreachNotificationNotApplicable()
        {
            string root = NewTempRoot();
            Write(root, "package.json", "{ \"name\": \"example-sdk\" }\n");
            Write(root, "src/Models.cs", "public class Customer { public string Email { get; set; } }\n");

            ControlResult breach = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-BREACH-NOTIFICATION");

            Assert.Equal(ControlStatus.NotApplicable, breach.status);
            Assert.NotEmpty(breach.Evidence);
            Assert.Empty(breach.Findings);
        }

        /// <summary>
        /// The log check distinguishes a raw value from a pseudonymised one. A line that hashes the address passes while
        /// the same line without the hash fails, so the control does not simply fail every log call that mentions a
        /// personal data field.
        /// </summary>
        [Fact]
        public void Audit_LogPii_RejectsRawValueAndAcceptsPseudonymisedValue()
        {
            string rawRoot = NewTempRoot();
            Write(rawRoot, "src/Logs.cs", "public class User { public string Email { get; set; } }\n"
                + "public class Logs { public void A(AuditLog logger, User u) { logger.LogInformation(\"user \" + u.Email); } }\n");

            string maskedRoot = NewTempRoot();
            Write(maskedRoot, "src/Logs.cs", "public class User { public string Email { get; set; } }\n"
                + "public class Logs { public void A(AuditLog logger, User u) { logger.LogInformation(\"user {U}\", Pseudonymiser.Hash(u.Email)); } }\n");

            Assert.Equal(ControlStatus.Fail, FindControl(GdprAuditor.Audit(new CollectorContext(rawRoot), "1.0.0"), "GDPR-LOG-PII").status);
            Assert.Equal(ControlStatus.Pass, FindControl(GdprAuditor.Audit(new CollectorContext(maskedRoot), "1.0.0"), "GDPR-LOG-PII").status);
        }

        /// <summary>
        /// The auditor is called without a checkout, without a tool version and with a blank tool version. Each call
        /// must be refused before any file is read, naming the bad input, so an audit cannot be attributed to no tool
        /// or started from no path.
        /// </summary>
        [Fact]
        public void Audit_MissingInputs_AreRefused()
        {
            CollectorContext context = new CollectorContext(NewTempRoot());

            // The nulls are deliberate: the test proves the non-nullable parameters reject them. The call goes through
            // DynamicInvoke so no null literal reaches a non-nullable parameter.
            Func<CollectorContext, string, ComplianceRun> audit = GdprAuditor.Audit;
            Assert.Equal("context", AssertRejectsNull(audit, new object?[] { null, "1.0.0" }));
            Assert.Equal("toolVersion", AssertRejectsNull(audit, new object?[] { context, null }));
            Assert.Equal("toolVersion", Assert.Throws<ArgumentOutOfRangeException>(
                () => GdprAuditor.Audit(context, "  ")).ParamName);
        }

        /// <summary>
        /// A checkout with no personal data and no inventory reports the inventory control as not applicable with the
        /// reason in evidence, instead of inventing a failure for a service that handles no personal data.
        /// </summary>
        [Fact]
        public void Audit_NoPersonalData_MarksInventoryNotApplicable()
        {
            string root = NewTempRoot();
            Write(root, "src/Health.cs", "public class Health { public bool IsRunning { get; set; } }\n");

            ControlResult inventory = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-DATA-INVENTORY");

            Assert.Equal(ControlStatus.NotApplicable, inventory.status);
            Assert.NotEmpty(inventory.Evidence);
            Assert.Empty(inventory.Findings);
        }

        /// <summary>
        /// The privacy-by-default check only fails a privacy setting that defaults to true. The same declaration with a
        /// false default passes, which proves the control reads the default instead of the setting name.
        /// </summary>
        [Fact]
        public void Audit_PrivacyByDefault_RejectsDefaultOnAndAcceptsDefaultOff()
        {
            string onRoot = NewTempRoot();
            Write(onRoot, "src/Settings.cs", "public class Settings { public bool AnalyticsConsent { get; set; } = true; }\n");

            string offRoot = NewTempRoot();
            Write(offRoot, "src/Settings.cs", "public class Settings { public bool AnalyticsConsent { get; set; } = false; }\n");

            Assert.Equal(ControlStatus.Fail, FindControl(GdprAuditor.Audit(new CollectorContext(onRoot), "1.0.0"), "GDPR-PRIVACY-BY-DEFAULT").status);
            Assert.Equal(ControlStatus.Pass, FindControl(GdprAuditor.Audit(new CollectorContext(offRoot), "1.0.0"), "GDPR-PRIVACY-BY-DEFAULT").status);
        }

        /// <summary>
        /// A .NET API deployed by a Platform-as-a-Service build file carries no Dockerfile, so the library scope must read
        /// the platform configuration: a project plus a railway.json is a deployed service and still fails without a
        /// breach hook.
        /// </summary>
        [Fact]
        public void Audit_RailwayServiceWithoutBreachHook_Fails()
        {
            string root = NewTempRoot();
            Write(root, "src/Api.csproj", "<Project Sdk=\"Microsoft.NET.Sdk.Web\"></Project>\n");
            Write(root, "railway.json", "{ \"build\": { \"builder\": \"NIXPACKS\" } }\n");
            Write(root, "src/Models.cs", "public class Customer { public string Email { get; set; } }\n");

            ControlResult breach = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-BREACH-NOTIFICATION");

            Assert.Equal(ControlStatus.Fail, breach.status);
            Assert.NotEmpty(breach.Findings);
        }

        /// <summary>
        /// The run must carry the GDPR framework, a stable id, the tool version it was given, one control per catalog
        /// entry and the readiness disclaimer, and it must survive a JSON round trip. A run that loses any of these
        /// cannot be filed as an audit record or compared with an earlier one.
        /// </summary>
        [Fact]
        public void Audit_RunCarriesFrameworkVersionAndDisclaimer()
        {
            ComplianceRun run = AuditFixture("clean");

            Assert.Equal(ComplianceFramework.Gdpr, run.framework);
            Assert.Equal("gdpr", run.Id);
            Assert.Equal("1.0.0", run.ToolVersion);
            Assert.Equal(ComplianceRun.DisclaimerText, run.Disclaimer);
            Assert.Equal(GdprControlCatalog.All.Count, run.Controls.Count);

            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ControlResult control in run.Controls)
            {
                Assert.True(ids.Add(control.ControlId), "Control " + control.ControlId + " appears twice.");
            }

            ComplianceRun roundTripped = ComplianceJson.Deserialize(ComplianceJson.Serialize(run));
            Assert.Equal(run.Controls.Count, roundTripped.Controls.Count);
            Assert.Equal(ComplianceFramework.Gdpr, roundTripped.framework);
        }

        /// <summary>
        /// A transfer document that forgets one processor produces Partial with a finding at the processor call, not a
        /// pass. This proves the check compares every detected endpoint with the record instead of accepting any
        /// transfer document.
        /// </summary>
        [Fact]
        public void Audit_Transfers_FlagsAProcessorTheRecordForgets()
        {
            string root = NewTempRoot();
            Write(root, "src/Client.cs", "public class Client { public void Send() { var a = \"https://api.sendgrid.com/v3/mail/send\"; var b = \"https://api.stripe.com/v1/customers\"; } }\n");
            Write(root, "docs/gdpr/transfers.md", "SendGrid transfers rely on the standard contractual clauses.\n");

            ControlResult transfers = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-TRANSFERS");

            Assert.Equal(ControlStatus.Partial, transfers.status);
            Assert.Contains(transfers.Findings, item => item.Message.Contains("api.stripe.com", StringComparison.Ordinal) && item.line > 0);
        }

        /// <summary>
        /// A checkout-wide failure points at production source, never at a test project, even when the test project sorts
        /// first and holds the first personal data field. On the API every data-subject finding pointed at a search test,
        /// which sent the reader to the wrong file.
        /// </summary>
        [Fact]
        public void CheckoutWideFinding_AnchorsAtProductionSource_NotTestProject()
        {
            string root = NewTempRoot();
            Write(root, "Aaa.SearchEngine.Tests/EndToEndTests.cs", "public class EndToEndTests { public string Email { get; set; } }\n");
            Write(root, "Zzz.Api/Models/Customer.cs", "public class Customer { public string Email { get; set; } }\n");

            ComplianceRun run = GdprAuditor.Audit(new CollectorContext(root), "1.0.0");

            foreach (string controlId in new[]
            {
                "GDPR-DATA-INVENTORY", "GDPR-LAWFUL-BASIS", "GDPR-DSR-ACCESS", "GDPR-DSR-RECTIFICATION",
                "GDPR-DSR-ERASURE", "GDPR-DSR-PORTABILITY", "GDPR-DSR-OBJECTION"
            })
            {
                ControlResult control = FindControl(run, controlId);
                Assert.Equal(ControlStatus.Fail, control.status);
                Assert.NotEmpty(control.Findings);
                foreach (Finding finding in control.Findings)
                {
                    Assert.Equal("Zzz.Api/Models/Customer.cs", finding.FilePath);
                    Assert.DoesNotContain("Tests", finding.FilePath, StringComparison.Ordinal);
                    Assert.True(finding.line > 0);
                }
            }
        }

        /// <summary>
        /// Removes every throwaway root this class created.
        /// </summary>
        public void Dispose()
        {
            foreach (string root in TempRoots)
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        /// <summary>
        /// A class named <c>DataExporter</c> only starts with the export word, so it is not a portability handler: the name
        /// ends on a lower-case word, which an order CSV exporter does, and Article 20 still fails.
        /// </summary>
        [Fact]
        public void DsrPortability_DataExporterClass_DoesNotPass()
        {
            string root = NewTempRoot();
            Write(root, "src/Services/DataExporter.cs", "public class DataExporter\n{\n    public string Write()\n    {\n        return string.Empty;\n    }\n}\n");

            ControlResult portability = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-DSR-PORTABILITY");

            Assert.Equal(ControlStatus.Fail, portability.status);
        }

        /// <summary>
        /// A service class named for the export, <c>GdprExportService</c>, counts as portability handler evidence, so a
        /// checkout whose export lives in a service rather than a route still passes.
        /// </summary>
        [Fact]
        public void DsrPortability_GdprExportServiceClass_Passes()
        {
            string root = NewTempRoot();
            Write(root, "src/Services/GdprExportService.cs", "public class GdprExportService\n{\n    public byte[] Build()\n    {\n        return new byte[0];\n    }\n}\n");

            ControlResult portability = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-DSR-PORTABILITY");

            Assert.Equal(ControlStatus.Pass, portability.status);
            Assert.Contains(portability.Evidence, item => string.Equals(item.FilePath, "src/Services/GdprExportService.cs", StringComparison.Ordinal) && item.line == 1);
        }

        /// <summary>
        /// A portability route written with a hyphen, <c>[HttpGet("export-data")]</c>, passes, because the check compares
        /// route text after it drops the separators. The API serves portability there, and the old token list only spelled
        /// <c>gdpr/export</c> and <c>exportmydata</c>, so the control failed a real endpoint.
        /// </summary>
        [Fact]
        public void DsrPortability_HyphenatedExportDataRoute_Passes()
        {
            string root = NewTempRoot();
            Write(root, "src/Controllers/UserController.cs", "public class UserController\n{\n    [HttpGet(\"export-data\")]\n    public IActionResult Download()\n    {\n        return Ok();\n    }\n}\n");

            ControlResult portability = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-DSR-PORTABILITY");

            Assert.Equal(ControlStatus.Pass, portability.status);
            Assert.Contains(portability.Evidence, item => string.Equals(item.FilePath, "src/Controllers/UserController.cs", StringComparison.Ordinal) && item.line == 3);
        }

        /// <summary>
        /// A field whose type mentions the export, <c>private readonly DataExporter _exporter;</c>, is not a portability
        /// handler, so an order CSV exporter field does not pass Article 20. Only a class named for the export counts.
        /// </summary>
        [Fact]
        public void DsrPortability_UnrelatedDataExporterField_DoesNotPass()
        {
            string root = NewTempRoot();
            Write(
                root,
                "src/Services/OrderCsvExporter.cs",
                "public class OrderCsvExporter\n{\n    private readonly DataExporter _exporter;\n\n    public string Build()\n    {\n        return _exporter.Write();\n    }\n}\n");

            ControlResult portability = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-DSR-PORTABILITY");

            Assert.Equal(ControlStatus.Fail, portability.status);
        }

        /// <summary>
        /// A write to <c>profile</c> under a class route that names the account, <c>[Route("api/account")]</c>, is
        /// rectification of the data subject's record even when the class name does not say so.
        /// </summary>
        [Fact]
        public void DsrRectification_AccountRouteScope_Passes()
        {
            string root = NewTempRoot();
            Write(
                root,
                "src/Controllers/SettingsController.cs",
                "[Route(\"api/account\")]\npublic class SettingsController\n{\n    [HttpPut(\"profile\")]\n    public IActionResult Save()\n    {\n        return Ok();\n    }\n}\n");

            ControlResult rectification = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-DSR-RECTIFICATION");

            Assert.Equal(ControlStatus.Pass, rectification.status);
            Assert.Contains(rectification.Evidence, item => string.Equals(item.FilePath, "src/Controllers/SettingsController.cs", StringComparison.Ordinal) && item.line == 4);
        }

        /// <summary>
        /// Rectification served as <c>[HttpPut("profile")]</c> passes. A write to the signed-in user's profile is the
        /// usual shape of the right on an API, and the token list alone cannot see it.
        /// </summary>
        [Fact]
        public void DsrRectification_HttpPutProfileRoute_Passes()
        {
            string root = NewTempRoot();
            Write(root, "src/Controllers/UserController.cs", "public class UserController\n{\n    [HttpPut(\"profile\")]\n    public IActionResult Save()\n    {\n        return Ok();\n    }\n}\n");

            ControlResult rectification = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-DSR-RECTIFICATION");

            Assert.Equal(ControlStatus.Pass, rectification.status);
            Assert.Contains(rectification.Evidence, item => string.Equals(item.FilePath, "src/Controllers/UserController.cs", StringComparison.Ordinal) && item.line == 3);
        }

        /// <summary>
        /// A write to <c>profile</c> in a controller for another resource, <c>DreamsController</c>, is not rectification of
        /// the data subject's record, so the right still fails. On the API this route made the control pass while the user
        /// endpoint sat elsewhere, which pointed the reader at the wrong file.
        /// </summary>
        [Fact]
        public void DsrRectification_UnrelatedProfileWrite_DoesNotPass()
        {
            string root = NewTempRoot();
            Write(root, "src/Controllers/DreamsController.cs", "public class DreamsController\n{\n    [HttpPut(\"profile\")]\n    public IActionResult Save()\n    {\n        return Ok();\n    }\n}\n");

            ControlResult rectification = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-DSR-RECTIFICATION");

            Assert.Equal(ControlStatus.Fail, rectification.status);
        }

        /// <summary>
        /// A compliance baseline, a document or a test that names the right is not an endpoint, so none of them passes
        /// the control.
        /// </summary>
        [Fact]
        public void DsrRights_BaselineJsonDocsAndTests_AreNotEvidence()
        {
            string root = NewTempRoot();
            Write(root, "compliance/baseline-gdpr.json", "{\"failingControls\": [\"GDPR-DSR-RECTIFICATION\", \"GDPR-DSR-PORTABILITY\"]}\n");
            Write(root, "docs/privacy.md", "We support rectification and data portability.\n");
            Write(root, "App.Tests/ExportTests.cs", "[HttpGet(\"export-data\")] [HttpPut(\"profile\")]\n");
            Write(root, "src/Models.cs", "public class Customer { public string Email { get; set; } }\n");

            ComplianceRun run = GdprAuditor.Audit(new CollectorContext(root), "1.0.0");

            Assert.Equal(ControlStatus.Fail, FindControl(run, "GDPR-DSR-RECTIFICATION").status);
            Assert.Equal(ControlStatus.Fail, FindControl(run, "GDPR-DSR-PORTABILITY").status);
        }

        /// <summary>
        /// A comment, a C# named argument, string text and a run-time assignment on an existing object are not declared
        /// defaults, so the control passes, whatever privacy word they carry.
        /// </summary>
        [Fact]
        public void PrivacyByDefault_CommentsNamedArgumentsAndRuntimeAssignments_AreNotDefaults()
        {
            string root = NewTempRoot();
            Write(
                root,
                "src/Flags.cs",
                "flags[\"ANALYTICS_ROLLUP_ENABLED\"] = true;\n"
                    + "bool useSharedCache = true; // marketing team asked for it\n"
                    + "// Runs when ORDER_TRACKING_SLA_WATCH_ENABLED=true.\n"
                    + "Ship(order, hasTracking: true);\n"
                    + "Fail(\"needs AcceptConsent: true\");\n"
                    + "doc.TrackingAddedEmailSent = true;\n"
                    + "settings.MarketingEmails = true;\n");

            ControlResult privacy = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-PRIVACY-BY-DEFAULT");

            Assert.Equal(ControlStatus.Pass, privacy.status);
            Assert.Empty(privacy.Findings);
        }

        /// <summary>
        /// A marketing email toggle that defaults to true in production source still fails, so skipping test fixtures
        /// and operational flags does not weaken the control: <c>marketing</c> is a whole segment of the setting name.
        /// </summary>
        [Fact]
        public void PrivacyByDefault_MarketingEmailsDefaultTrue_StillFails()
        {
            string root = NewTempRoot();
            Write(
                root,
                "src/FeatureFlags.cs",
                "public static class Options { public static readonly Dictionary<string, bool> Defaults = new() { [\"MARKETING_EMAILS_ENABLED\"] = true }; }\n");

            ControlResult privacy = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-PRIVACY-BY-DEFAULT");

            Assert.Equal(ControlStatus.Fail, privacy.status);
            Assert.Contains(privacy.Findings, item =>
                item.FilePath != null
                && item.FilePath.EndsWith("src/FeatureFlags.cs", StringComparison.Ordinal)
                && item.line == 1);
        }

        /// <summary>
        /// An opt-in flag assigned true turns processing on, so it still fails.
        /// </summary>
        [Fact]
        public void PrivacyByDefault_MarketingOptInAssignedTrue_StillFails()
        {
            string root = NewTempRoot();
            Write(
                root,
                "src/FeatureFlags.cs",
                "public static class Options { public static readonly Dictionary<string, bool> Defaults = new() { [\"marketingOptIn\"] = true }; }\n");

            ControlResult privacy = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-PRIVACY-BY-DEFAULT");

            Assert.Equal(ControlStatus.Fail, privacy.status);
            Assert.Single(privacy.Findings);
        }

        /// <summary>
        /// An opt-out flag assigned true means the person opted out, which is the privacy-protective state, so the
        /// control passes for opt-out literals in Python, C# and JSON-style source.
        /// </summary>
        [Fact]
        public void PrivacyByDefault_MarketingOptOutAssignedTrue_IsNotReported()
        {
            string root = NewTempRoot();
            Write(root, "tools/migrations/backfill.py", "update = {\"$set\": {\"marketingOptOut\": True}}\n");
            Write(root, "src/Suppress.cs", "public static class Suppress { public static readonly Dictionary<string, bool> Defaults = new() { [\"MARKETING_OPTED_OUT\"] = true, [\"TRACKING_DISABLED\"] = true, [\"newsletterUnsubscribed\"] = true }; }\n");

            ControlResult privacy = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-PRIVACY-BY-DEFAULT");

            Assert.Equal(ControlStatus.Pass, privacy.status);
            Assert.Empty(privacy.Findings);
        }

        /// <summary>
        /// An analytics rollup job that is enabled by default is an internal operational flag, not a user privacy
        /// toggle, so the control passes: the privacy words must be whole segments of the setting name, which is why
        /// <c>analytics</c> alone no longer counts and <c>share</c> never matches <c>shared</c>.
        /// </summary>
        [Fact]
        public void PrivacyByDefault_OperationalAnalyticsJobFlag_IsNotAPrivacySetting()
        {
            string root = NewTempRoot();
            Write(
                root,
                "src/FeatureFlags.cs",
                "public static class FeatureFlags { public static readonly Dictionary<string, bool> Defaults = new() { [\"ANALYTICS_ROLLUP_ENABLED\"] = true, [\"AMAZON_SHIPMENT_CONFIRM_ENABLED\"] = true, [\"SHARED_CACHE_ENABLED\"] = true, [\"OPTIONAL_TELEMETRY_ENABLED\"] = true }; }\n");

            ControlResult privacy = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-PRIVACY-BY-DEFAULT");

            Assert.Equal(ControlStatus.Pass, privacy.status);
            Assert.Empty(privacy.Findings);
        }

        /// <summary>
        /// A privacy flag set to false on the same line as an operational flag set to true passes, so the control ties
        /// the privacy word to the value it is assigned: only the setting written before <c>= true</c> counts, in
        /// either order on the line.
        /// </summary>
        [Fact]
        public void PrivacyByDefault_PrivacyFlagOffNextToOperationalFlagOn_IsNotReported()
        {
            string root = NewTempRoot();
            Write(
                root,
                "src/FeatureFlags.cs",
                "public static class FeatureFlags { public static readonly Dictionary<string, bool> Defaults = new() { [\"TRACKING_EMAILS_ENABLED\"] = false, [\"CACHE_ENABLED\"] = true, [\"ANALYTICS_ROLLUP_ENABLED\"] = true, [\"MARKETING_EMAILS_ENABLED\"] = false }; }\n");

            ControlResult privacy = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-PRIVACY-BY-DEFAULT");

            Assert.Equal(ControlStatus.Pass, privacy.status);
            Assert.Empty(privacy.Findings);
        }

        /// <summary>
        /// A privacy toggle declared on, as an auto-property, an object literal key or an upper-case constant, fails in
        /// every common spelling, and so does a member of <c>this</c> that a constructor turns on.
        /// </summary>
        [Fact]
        public void PrivacyByDefault_PropertyLiteralConstantAndThisDefaults_Fail()
        {
            string root = NewTempRoot();
            Write(root, "src/Settings.cs", "public class Settings { public bool MarketingEmails { get; set; } = true; }\n");
            Write(root, "web/prefs.ts", "const prefs = { shareData: true };\n");
            Write(root, "app/settings.py", "NEWSLETTER_OPT_IN = True\n");
            Write(root, "web/model.js", "class Model { constructor() { this.tracking = true; } }\n");

            ControlResult privacy = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-PRIVACY-BY-DEFAULT");

            Assert.Equal(ControlStatus.Fail, privacy.status);
            Assert.Equal(4, privacy.Findings.Count);
        }

        /// <summary>
        /// A marketing flag set to true inside a test project is a fixture and not a runtime default, so the control
        /// passes: a catalog guard that names the flags of the service must not be reported as shipping privacy on.
        /// </summary>
        [Fact]
        public void PrivacyByDefault_TestProjectFixture_IsIgnored()
        {
            string root = NewTempRoot();
            Write(
                root,
                "AnointedAutomation.API.Tests/Architecture/FeatureFlagCatalogGuardTests.cs",
                "public class FeatureFlagCatalogGuardTests { private static readonly Dictionary<string, bool> Flags = new() { [\"MARKETING_EMAILS_ENABLED\"] = true }; }\n");

            ControlResult privacy = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-PRIVACY-BY-DEFAULT");

            Assert.Equal(ControlStatus.Pass, privacy.status);
            Assert.Empty(privacy.Findings);
        }

        /// <summary>
        /// A toggle word only counts as a whole word of the setting name, never as a fragment of a longer word.
        /// </summary>
        /// <param name="name">The setting name.</param>
        /// <param name="expected">Whether it is a privacy toggle.</param>
        [Theory]
        [InlineData("MarketingEmails", true)]
        [InlineData("ANALYTICS_CONSENT", true)]
        [InlineData("shareData", true)]
        [InlineData("share-data", true)]
        [InlineData("trackingEnabled", true)]
        [InlineData("ANALYTICS_ROLLUP_ENABLED", false)]
        [InlineData("SharedCache", false)]
        [InlineData("shareLink", false)]
        [InlineData("optionalStep", false)]
        [InlineData("orderTrackingSla", true)]
        [InlineData("backtrackingSearch", false)]
        [InlineData("marketingOptOut", false)]
        [InlineData("MARKETING_OPTED_OUT", false)]
        [InlineData("marketingOPTOUT", false)]
        [InlineData("newsletterUnsubscribed", false)]
        [InlineData("trackingSuppressed", false)]
        [InlineData("profilingDisabled", false)]
        [InlineData("marketingOptIn", true)]
        [InlineData("removeTrackingParameters", false)]
        [InlineData("strip_tracking_parameters", false)]
        [InlineData("trackingParameters", true)]
        [InlineData("removeTrackingParametersAndEnableMarketing", true)]
        public void PrivacyByDefault_ToggleName_MatchesWholeWordsOnly(string name, bool expected)
        {
            Assert.Equal(expected, GdprPrivacyByDefaultCollector.IsPrivacyName(name));
        }

        private static string? AssertRejectsNull(Delegate method, object?[] arguments)
        {
            TargetInvocationException thrown = Assert.Throws<TargetInvocationException>(() => method.DynamicInvoke(arguments));
            ArgumentNullException inner = Assert.IsType<ArgumentNullException>(thrown.InnerException);
            return inner.ParamName;
        }

        /// <summary>
        /// Audits one fixture directory.
        /// </summary>
        /// <param name="name">The fixture directory name.</param>
        /// <returns>The run.</returns>
        private static ComplianceRun AuditFixture(string name)
        {
            string root = Path.Combine(AppContext.BaseDirectory, "Fixtures", "gdpr", name);
            Assert.True(Directory.Exists(root), "The fixture is missing: " + root);
            return GdprAuditor.Audit(new CollectorContext(root), "1.0.0");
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
        /// Creates a unique throwaway root and remembers it for cleanup.
        /// </summary>
        /// <returns>The root path.</returns>
        private string NewTempRoot()
        {
            string root = Path.Combine(Path.GetTempPath(), "aa-gdpr-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            TempRoots.Add(root);
            return root;
        }

        /// <summary>
        /// Writes a file under a throwaway root, creating its directory.
        /// </summary>
        /// <param name="root">The root.</param>
        /// <param name="relativePath">The file path relative to the root.</param>
        /// <param name="text">The file contents.</param>
        private static void Write(string root, string relativePath, string text)
        {
            string path = Path.Combine(root, relativePath);
            string? directory = Path.GetDirectoryName(path);
            Assert.NotNull(directory);
            Directory.CreateDirectory(directory);
            File.WriteAllText(path, text);
        }
    }
}
