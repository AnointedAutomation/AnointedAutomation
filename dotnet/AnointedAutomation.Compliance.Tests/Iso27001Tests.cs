// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Unit tests for the ISO/IEC 27001 Annex A controls that issue #713 maps to code and configuration checks, and for
    /// the Statement of Applicability draft generated from the run. Each test builds a throwaway checkout so one
    /// control is proved on one pattern rather than on the shared fixture.
    /// </summary>
    public class Iso27001Tests
    {

        /// <summary>
        /// Proves that the asset inventory control fails when the code handles personal data and the checkout holds no
        /// inventory and no dependency manifest, because nothing then lists what the service relies on.
        /// </summary>
        [Fact]
        public void AssetInventory_FailsWhenDataIsHandledWithoutAnyManifest()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Customer.cs.txt", "public class Customer { public string Email { get; set; } }\n");

            ControlResult control = Find(root, "ISO27001-A.5.9-ASSET-INVENTORY");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/Customer.cs.txt", finding.FilePath);
            Assert.True(finding.line > 0);
        }

        /// <summary>
        /// Proves that a dependency manifest inventories the components the service relies on, so the asset inventory
        /// control passes where the code handles data and a manifest lists the dependencies.
        /// </summary>
        [Fact]
        public void AssetInventory_PassesOnDependencyManifest()
        {
            using TempRoot root = new TempRoot();
            root.Write("package.json", "{ \"name\": \"example-service\", \"dependencies\": {} }\n");
            root.Write("src/Customer.cs.txt", "public class Customer { public string Email { get; set; } }\n");

            ControlResult control = Find(root, "ISO27001-A.5.9-ASSET-INVENTORY");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }
        /// <summary>
        /// Proves that the auditor reports one result per control in the ISO/IEC 27001 catalog, under the ISO framework
        /// and run id, so the documented catalog and the run can never drift apart.
        /// </summary>
        [Fact]
        public void Audit_ReturnsOneResultPerCatalogControl()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Health.cs.txt", "public class Health { public bool IsRunning { get; set; } }\n");

            ComplianceRun run = Iso27001Auditor.Audit(new CollectorContext(root.Path), "1.0.0");

            Assert.Equal(ComplianceFramework.Iso27001, run.framework);
            Assert.Equal("iso27001", run.Id);
            Assert.Equal(Iso27001ControlCatalog.All.Count, run.Controls.Count);
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ControlResult control in run.Controls)
            {
                Assert.True(ids.Add(control.ControlId), "Control " + control.ControlId + " appears twice.");
            }

            foreach (FrameworkControlDefinition definition in Iso27001ControlCatalog.All)
            {
                Assert.Contains(definition.Id, ids);
            }
        }

        /// <summary>
        /// Proves that change management fails when the checkout has no pipeline, because nothing then tests a change
        /// before it lands.
        /// </summary>
        [Fact]
        public void ChangeManagement_FailsWithoutAPipeline()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Api.cs.txt", "public class Api { public int Count { get; set; } }\n");

            ControlResult control = Find(root, "ISO27001-A.8.32-CHANGE-MANAGEMENT");

            Assert.Equal(ControlStatus.Fail, control.status);
            Assert.NotEmpty(control.Findings);
        }

        /// <summary>
        /// Proves that change management fails when a pipeline tests the change but nothing requires a second person to
        /// review it.
        /// </summary>
        [Fact]
        public void ChangeManagement_FailsWithoutAReviewRequirement()
        {
            using TempRoot root = new TempRoot();
            root.Write(".github/workflows/ci.yml", "name: ci\non:\n  pull_request:\njobs:\n  test:\n    steps:\n      - run: dotnet test\n");
            root.Write("src/Api.cs.txt", "public class Api { public int Count { get; set; } }\n");

            ControlResult control = Find(root, "ISO27001-A.8.32-CHANGE-MANAGEMENT");

            Assert.Equal(ControlStatus.Fail, control.status);
            Assert.Contains("review", Assert.Single(control.Findings).Message);
        }

        /// <summary>
        /// Proves that change management passes when a pipeline tests every change and a code owner file requires a
        /// review before it lands.
        /// </summary>
        [Fact]
        public void ChangeManagement_PassesWithAPipelineAndCodeOwners()
        {
            using TempRoot root = new TempRoot();
            root.Write(".github/workflows/ci.yml", "name: ci\non:\n  pull_request:\njobs:\n  test:\n    steps:\n      - run: dotnet test\n");
            root.Write(".github/CODEOWNERS", "* @owner\n");
            root.Write("src/Api.cs.txt", "public class Api { public int Count { get; set; } }\n");

            ControlResult control = Find(root, "ISO27001-A.8.32-CHANGE-MANAGEMENT");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a data inventory which declares fields without a classification fails, because nobody can then
        /// tell which of the fields is confidential.
        /// </summary>
        [Fact]
        public void Classification_FailsInventoryWithoutAClassification()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "data-inventory.yaml",
                "personalData:\n  - field: customer.email\n    purpose: sign-in\n    retention: 12 months\n");

            ControlResult control = Find(root, "ISO27001-A.5.12-CLASSIFICATION");

            Assert.Equal(ControlStatus.Fail, control.status);
            Assert.Equal("data-inventory.yaml", Assert.Single(control.Findings).FilePath);
        }

        /// <summary>
        /// Proves that classification is not applicable when the checkout declares no data inventory, because the data
        /// inventory control already reports the missing inventory and no field exists to classify.
        /// </summary>
        [Fact]
        public void Classification_NotApplicableWithoutAnInventory()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Customer.cs.txt", "public class Customer { public string Email { get; set; } }\n");

            ControlResult control = Find(root, "ISO27001-A.5.12-CLASSIFICATION");

            Assert.Equal(ControlStatus.NotApplicable, control.status);
            Assert.NotEmpty(control.Evidence);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a data inventory which classifies its fields passes, because the code evidence for classification
        /// is the label on the inventory entry.
        /// </summary>
        [Fact]
        public void Classification_PassesClassifiedInventory()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "data-inventory.yaml",
                "personalData:\n  - field: customer.email\n    classification: confidential\n    purpose: sign-in\n    retention: 12 months\n");

            ControlResult control = Find(root, "ISO27001-A.5.12-CLASSIFICATION");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that an insecure configuration default fails configuration management, at the line that enables it,
        /// because a hardened baseline would not ship it.
        /// </summary>
        [Fact]
        public void ConfigurationManagement_FailsAnInsecureDefault()
        {
            using TempRoot root = new TempRoot();
            root.Write("appsettings.json", "{\n  \"Debug\": true\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.9-CONFIGURATION-MANAGEMENT");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("appsettings.json", finding.FilePath);
            Assert.Equal(2, finding.line);
        }

        /// <summary>
        /// Proves that <c>"httpOnly": false</c> in a JSON configuration file still fails configuration management, at
        /// the line that sets it, because there it really is a shipped default a hardened baseline would not have.
        /// </summary>
        [Fact]
        public void ConfigurationManagement_FailsOnHttpOnlyFalseInJsonConfig()
        {
            using TempRoot root = new TempRoot();
            root.Write("appsettings.json", "{\n  \"Cookie\": {\n    \"httpOnly\": false\n  }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.9-CONFIGURATION-MANAGEMENT");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("appsettings.json", finding.FilePath);
            Assert.Equal(3, finding.line);
        }

        /// <summary>
        /// Proves that a named argument <c>httpOnly: false</c> in code does not fail configuration management: it is a
        /// call argument, not a configuration default, and a CSRF double-submit cookie must stay readable by script.
        /// </summary>
        [Fact]
        public void ConfigurationManagement_IgnoresHttpOnlyFalseNamedArgumentInCode()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "AnointedAutomation.API/Services/Auth/SessionCookie.cs",
                "public class SessionCookie\n{\n    public void Append(string name, string value)\n    {\n        AppendCookie(name, value, httpOnly: false);\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.9-CONFIGURATION-MANAGEMENT");

            Assert.NotEqual(ControlStatus.Fail, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a committed configuration baseline without an insecure default passes configuration management.
        /// </summary>
        [Fact]
        public void ConfigurationManagement_PassesACleanBaseline()
        {
            using TempRoot root = new TempRoot();
            root.Write("appsettings.json", "{\n  \"Logging\": { \"LogLevel\": \"Warning\" }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.9-CONFIGURATION-MANAGEMENT");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a log call which passes a secret fails data leakage prevention, at the call's line, because the
        /// value leaves the process in the log.
        /// </summary>
        [Fact]
        public void DataLeakagePrevention_FailsALoggedSecret()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Diagnostics.cs.txt",
                "public class Diagnostics\n{\n    public void Record(string secret)\n    {\n        trace.Write(secret);\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.12-DATA-LEAKAGE-PREVENTION");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/Diagnostics.cs.txt", finding.FilePath);
            Assert.Equal(5, finding.line);
        }

        /// <summary>
        /// Proves that a log line which carries no secret passes data leakage prevention, so ordinary logging is never
        /// reported as a leak.
        /// </summary>
        [Fact]
        public void DataLeakagePrevention_PassesWhenNoSecretIsLogged()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Worker.cs.txt",
                "public class Worker\n{\n    public void Run()\n    {\n        auditLog.LogInformation(\"work started\");\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.12-DATA-LEAKAGE-PREVENTION");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that an interpolated secret variable still fails, at the call's line, because stripping the message text
        /// keeps the interpolation hole: <c>$\"... {password}\"</c> is still an argument that reaches the log.
        /// </summary>
        [Fact]
        public void DataLeakage_FailsOnInterpolatedPasswordVariable()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Services/SessionService.cs.txt",
                "public class SessionService\n{\n    public void Record(string password)\n    {\n        _logger.LogWarning($\"Session could not be renewed with {password}\");\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.12-DATA-LEAKAGE-PREVENTION");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/Services/SessionService.cs.txt", finding.FilePath);
            Assert.Equal(5, finding.line);
        }

        /// <summary>
        /// Proves that a log call nested inside another call still fails, so <c>return Wrap(log.Error(secret));</c> is not
        /// skipped because only the outer call's name is read.
        /// </summary>
        [Fact]
        public void DataLeakage_FailsOnLogCallInsideAnotherCall()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Services/WrappedLogger.cs.txt",
                "public class WrappedLogger\n{\n    public object Report(string secret)\n    {\n        return Wrap(log.Error(secret));\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.12-DATA-LEAKAGE-PREVENTION");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/Services/WrappedLogger.cs.txt", finding.FilePath);
            Assert.Equal(5, finding.line);
        }

        /// <summary>
        /// Proves that a log call inside a condition still fails, so <c>if (password.Length &gt; 0) Console.WriteLine(password);</c>
        /// is not skipped: the walk from the argument finds the log call, not the condition's parenthesis.
        /// </summary>
        [Fact]
        public void DataLeakage_FailsOnLogCallInsideCondition()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Services/ConditionalLogger.cs.txt",
                "public class ConditionalLogger\n{\n    public void Report(string password)\n    {\n        if (password.Length > 0) Console.WriteLine(password);\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.12-DATA-LEAKAGE-PREVENTION");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/Services/ConditionalLogger.cs.txt", finding.FilePath);
            Assert.Equal(5, finding.line);
        }

        /// <summary>
        /// Proves that a log call inside a lambda passed to another call still fails, so
        /// <c>await Task.Run(() =&gt; _logger.LogWarning("k {0}", apiKey));</c> is not skipped because the outer call's name
        /// comes first.
        /// </summary>
        [Fact]
        public void DataLeakage_FailsOnLogCallInsideLambda()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Services/LambdaLogger.cs.txt",
                "public class LambdaLogger\n{\n    public async Task Record(string apiKey)\n    {\n        await Task.Run(() => _logger.LogWarning(\"k {0}\", apiKey));\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.12-DATA-LEAKAGE-PREVENTION");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/Services/LambdaLogger.cs.txt", finding.FilePath);
            Assert.Equal(5, finding.line);
        }

        /// <summary>
        /// Proves that a constructor call with a secret argument passes, so <c>new PrintfulWebhookState(secret, ...)</c>
        /// is not a leak: the name only starts with a log word, it is not a log call. The API reported this shape.
        /// </summary>
        [Fact]
        public void DataLeakage_IgnoresConstructorCallWithSecretArgument()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "AnointedAutomation.API/Webhooks/PrintfulWebhooks.cs.txt",
                "public class PrintfulWebhooks\n{\n    public void Track(string secret)\n    {\n        PrintfulWebhookState state = new PrintfulWebhookState(secret, \"issued\");\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.12-DATA-LEAKAGE-PREVENTION");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a helper declaration with a secret parameter is not a leak, so a method such as
        /// <c>LogFingerprint(string? secret) =&gt; Hash(secret);</c> passes: it hashes the value before it can reach a log.
        /// </summary>
        [Fact]
        public void DataLeakage_IgnoresMethodDeclarationWithSecretParameter()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Utilities/HashUtil.cs.txt",
                "public class HashUtil\n{\n    private static string LogFingerprint(string? secret) => Hash(secret);\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.12-DATA-LEAKAGE-PREVENTION");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a second constructor call with a secret argument passes, so
        /// <c>new PrintifyWebhookSignature(secret)</c> is not a leak; the API reported this shape as the second of the
        /// two Printful lines.
        /// </summary>
        [Fact]
        public void DataLeakage_IgnoresSecondConstructorCallWithSecretArgument()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "AnointedAutomation.API/Webhooks/PrintfulWebhooks.cs.txt",
                "public class PrintfulWebhooks\n{\n    public object Create(string secret)\n    {\n        return new PrintifyWebhookSignature(secret);\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.12-DATA-LEAKAGE-PREVENTION");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that secret words inside log message text are not arguments, so a message such as "(wrong current
        /// password) for user ..." passes; the API reported six false leaks of this shape.
        /// </summary>
        [Fact]
        public void DataLeakage_IgnoresSecretWordInsideLogMessageText()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Services/PasswordResetService.cs.txt",
                "public class PasswordResetService\n{\n    public void Refuse(User user)\n    {\n        _logger.LogWarning(\"Reset refused (wrong current password) for user {UserId}\", user.UserId);\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.12-DATA-LEAKAGE-PREVENTION");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a verify call with a secret argument passes, so
        /// <c>PrintifyWebhookSignature.Verify(rawBody, auth.Signature, secret)</c> is not a leak: the called name is
        /// <c>Verify</c> and only its receiver starts with a log word. The API reported this shape.
        /// </summary>
        [Fact]
        public void DataLeakage_IgnoresSignatureVerifyCallWithSecretArgument()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "AnointedAutomation.API/Webhooks/PrintifyWebhooks.cs.txt",
                "public class PrintifyWebhooks\n{\n    public bool Verify(string rawBody, Auth auth, string secret)\n    {\n        return PrintifyWebhookSignature.Verify(rawBody, auth.Signature, secret);\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.12-DATA-LEAKAGE-PREVENTION");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that the short abbreviations SoA and NDA only count as evidence when they stand as words: a document
        /// that merely contains "reasonable", "soap", "standard", "calendar" or "secondary" must not point the
        /// reviewer at an unrelated file.
        /// </summary>
        [Fact]
        public void HumanEvidence_IgnoresWordsThatMerelyContainTheAbbreviation()
        {
            using TempRoot root = new TempRoot();
            root.Write("docs/notes.md", "A reasonable soap and a standard calendar, with secondary notes.\n");

            Assert.DoesNotContain(Find(root, "ISO27001-STATEMENT-OF-APPLICABILITY").Evidence, item => string.Equals(item.Kind, "document", StringComparison.Ordinal));
            Assert.DoesNotContain(Find(root, "ISO27001-A.6.6-CONFIDENTIALITY-AGREEMENTS").Evidence, item => string.Equals(item.Kind, "document", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves that the abbreviations SoA and NDA still count as evidence when they stand as words, with the file and
        /// the line a reviewer must open.
        /// </summary>
        [Fact]
        public void HumanEvidence_MatchesTheAbbreviationAsAWholeWord()
        {
            using TempRoot root = new TempRoot();
            root.Write("docs/soa.md", "The SoA was approved by the steering committee.\n");
            root.Write("docs/nda.md", "Signed NDA on file.\n");

            EvidenceItem soa = Assert.Single(Find(root, "ISO27001-STATEMENT-OF-APPLICABILITY").Evidence, item => string.Equals(item.Kind, "document", StringComparison.Ordinal));
            Assert.Equal("docs/soa.md", soa.FilePath);
            Assert.Equal(1, soa.line);

            EvidenceItem nda = Assert.Single(Find(root, "ISO27001-A.6.6-CONFIDENTIALITY-AGREEMENTS").Evidence, item => string.Equals(item.Kind, "document", StringComparison.Ordinal));
            Assert.Equal("docs/nda.md", nda.FilePath);
            Assert.Equal(1, nda.line);
        }

        /// <summary>
        /// Proves that an administrative route without a role or policy guard fails privileged access, at the route's
        /// file and line, because any caller that reaches it holds the privileged action.
        /// </summary>
        [Fact]
        public void PrivilegedAccess_FailsAdminRouteWithoutAGuard()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Admin.cs.txt",
                "public class AdminApi\n{\n    [HttpGet(\"/admin/users\")]\n    public string All()\n    {\n        return \"all\";\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.2-PRIVILEGED-ACCESS");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/Admin.cs.txt", finding.FilePath);
            Assert.Equal(3, finding.line);
        }

        /// <summary>
        /// Proves that privileged access does not apply to a checkout that exposes no administrative route, so an
        /// ordinary public endpoint is never blamed for a control it cannot meet.
        /// </summary>
        [Fact]
        public void PrivilegedAccess_NotApplicableWithoutAPrivilegedRoute()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Api.cs.txt",
                "public class Api\n{\n    [HttpGet(\"/orders\")]\n    public string Get()\n    {\n        return \"ok\";\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.2-PRIVILEGED-ACCESS");

            Assert.Equal(ControlStatus.NotApplicable, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that an administrative route guarded by a role passes privileged access, so a restricted administrative
        /// surface is accepted.
        /// </summary>
        [Fact]
        public void PrivilegedAccess_PassesGuardedAdminRoute()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Admin.cs.txt",
                "public class AdminApi\n{\n    [Authorize(Roles = \"admin\")]\n    [HttpGet(\"/admin/users\")]\n    public string All()\n    {\n        return \"all\";\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.2-PRIVILEGED-ACCESS");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a stored credential compared as plain text fails secure authentication, because the stored value
        /// is readable and the comparison leaks its length.
        /// </summary>
        [Fact]
        public void SecureAuthentication_FailsPlaintextCredentialComparison()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Check.cs.txt",
                "public class PasswordCheck\n{\n    public bool Check(string password, string storedPassword)\n    {\n        return password == storedPassword;\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.5-SECURE-AUTHENTICATION");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/Check.cs.txt", finding.FilePath);
            Assert.Equal(5, finding.line);
        }

        /// <summary>
        /// Proves that a null check on a secret is not mistaken for a plaintext credential comparison, so ordinary guard
        /// code does not fail secure authentication.
        /// </summary>
        [Fact]
        public void SecureAuthentication_IgnoresANullCheckOnASecret()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Voice.cs.txt",
                "public class Voice\n{\n    public void Require(byte[] secret)\n    {\n        if (secret == null || secret.Length < 32)\n        {\n            throw new ArgumentException(\"short\");\n        }\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.5-SECURE-AUTHENTICATION");

            Assert.Equal(ControlStatus.NotApplicable, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a test harness is not product evidence: a test helper that compares a password as plain text to
        /// assert the code does not fail secure authentication, so the repository is judged on the code it ships.
        /// </summary>
        [Fact]
        public void SecureAuthentication_IgnoresTestHarnesses()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/tests/PasswordTests.cs",
                "public class PasswordTests\n{\n    public bool Check(string password, string storedPassword)\n    {\n        return password == storedPassword;\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.5-SECURE-AUTHENTICATION");

            Assert.NotEqual(ControlStatus.Fail, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that authentication without a strong factor is reported as Partial, because the control cannot prove a
        /// key derivation function or a second factor but the checkout does authenticate.
        /// </summary>
        [Fact]
        public void SecureAuthentication_PartialsAuthenticationWithoutAStrongFactor()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Startup.cs.txt",
                "public class Startup\n{\n    public void ConfigureServices(IServiceCollection services)\n    {\n        services.AddAuthentication(\"Bearer\").AddJwtBearer();\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.5-SECURE-AUTHENTICATION");

            Assert.Equal(ControlStatus.Partial, control.status);
            Assert.NotEmpty(control.Findings);
        }

        /// <summary>
        /// Proves that authentication with PKCE passes secure authentication, because proof-key binding is a strong
        /// authentication marker.
        /// </summary>
        [Fact]
        public void SecureAuthentication_PassesPkce()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Client.cs.txt",
                "public class Client\n{\n    public string Build()\n    {\n        return code_challenge;\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.5-SECURE-AUTHENTICATION");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that an audit key that only starts with the word "delete" is not reported as a query, because its
        /// literal has no SQL shape and reaches no query sink, so a correct controller stops failing secure coding.
        /// </summary>
        [Fact]
        public void SecureCoding_AuditKeyConcatenation_DeleteColon_IsNotAQuery()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/MerchantDiscountsController.cs.txt",
                "public class MerchantDiscountsController\n{\n    [HttpGet(\"/merchants/{id}/discounts\")]\n    public string AuditKey(string id)\n    {\n        return \"delete:\" + id;\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.28-SECURE-CODING");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a "delete from" statement built by concatenation still fails secure coding, so the tightened
        /// pattern keeps reporting a real query.
        /// </summary>
        [Fact]
        public void SecureCoding_DeleteFromConcatenation_StillFails()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Discounts.cs.txt",
                "public class Discounts\n{\n    [HttpGet(\"/discounts\")]\n    public string Delete(string id)\n    {\n        return database.ExecuteQuery(\"delete from discounts where id = \" + id);\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.28-SECURE-CODING");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/Discounts.cs.txt", finding.FilePath);
            Assert.Equal(6, finding.line);
        }

        /// <summary>
        /// Proves that a query built by concatenation fails secure coding, at the line that builds it, because user input
        /// becomes part of the statement.
        /// </summary>
        [Fact]
        public void SecureCoding_FailsAQueryBuiltByConcatenation()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Search.cs.txt",
                "public class SearchApi\n{\n    [HttpGet(\"/search\")]\n    public string Search(string term)\n    {\n        return database.ExecuteQuery(\"select * from patients where name = '\" + term + \"'\");\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.28-SECURE-CODING");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/Search.cs.txt", finding.FilePath);
            Assert.Equal(6, finding.line);
        }

        /// <summary>
        /// Proves that a statement built in pieces and passed to FromSqlRaw still fails secure coding, because the
        /// literal flows into a known query sink even when no single literal carries the whole SQL shape.
        /// </summary>
        [Fact]
        public void SecureCoding_FromSqlRawWithConcatenation_StillFails()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Discounts.cs.txt",
                "public class Discounts\n{\n    [HttpGet(\"/discounts\")]\n    public string All(string column)\n    {\n        return context.Discounts.FromSqlRaw(\"select \" + column + \" from discounts\").ToList().ToString();\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.28-SECURE-CODING");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/Discounts.cs.txt", finding.FilePath);
            Assert.Equal(6, finding.line);
        }

        /// <summary>
        /// Proves that a parameterised query passes secure coding, so the documented safe pattern is accepted.
        /// </summary>
        [Fact]
        public void SecureCoding_PassesAParameterisedQuery()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Search.cs.txt",
                "public class SearchApi\n{\n    public string Search(string term)\n    {\n        return database.ExecuteQuery(\"select * from patients where name = {0}\", term);\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.28-SECURE-CODING");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that an English message that happens to contain the word "update" is not reported as a query, so a
        /// user facing error string stops failing secure coding.
        /// </summary>
        [Fact]
        public void SecureCoding_ProseMessageWithUpdateWord_IsNotAQuery()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/MerchantSubscriptionsController.cs.txt",
                "public class MerchantSubscriptionsController\n{\n    [HttpGet(\"/merchants/{id}/subscriptions\")]\n    public string Error(string name)\n    {\n        return \"Could not update \" + name + \" because the subscription is active.\";\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.28-SECURE-CODING");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that the secure development life cycle control fails when the checkout runs no security testing, even
        /// when the rest of the practices are present.
        /// </summary>
        [Fact]
        public void SecureDevelopment_FailsWithoutSecurityTesting()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Api.cs.txt",
                "public class Api\n{\n    [HttpGet(\"/orders\")]\n    public string Get(string id)\n    {\n        if (!RequestValidator.IsValid(id))\n        {\n            return \"bad\";\n        }\n\n        return \"ok\";\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.25-SECURE-DEVELOPMENT");

            Assert.Equal(ControlStatus.Fail, control.status);
            Assert.Contains("security testing", Assert.Single(control.Findings).Message);
        }

        /// <summary>
        /// Proves that an endpoint with no input validation fails application security requirements, because the
        /// application then accepts input it never checked.
        /// </summary>
        [Fact]
        public void SecurityRequirements_FailsAnEndpointWithoutValidation()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Api.cs.txt",
                "public class Api\n{\n    [HttpGet(\"/orders\")]\n    public string Get()\n    {\n        return \"ok\";\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.26-SECURITY-REQUIREMENTS");

            Assert.Equal(ControlStatus.Fail, control.status);
            Assert.Equal("src/Api.cs.txt", Assert.Single(control.Findings).FilePath);
        }

        /// <summary>
        /// Proves that application security requirements do not apply to a checkout that exposes no endpoint.
        /// </summary>
        [Fact]
        public void SecurityRequirements_NotApplicableWithoutAnEndpoint()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Model.cs.txt", "public class Model { public int Id { get; set; } }\n");

            ControlResult control = Find(root, "ISO27001-A.8.26-SECURITY-REQUIREMENTS");

            Assert.Equal(ControlStatus.NotApplicable, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that an endpoint whose input is validated passes application security requirements.
        /// </summary>
        [Fact]
        public void SecurityRequirements_PassesAnEndpointWithValidation()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Api.cs.txt",
                "public class Api\n{\n    [HttpGet(\"/orders\")]\n    public string Get(string id)\n    {\n        if (!RequestValidator.IsValid(id))\n        {\n            return \"bad\";\n        }\n\n        return \"ok\";\n    }\n}\n");

            ControlResult control = Find(root, "ISO27001-A.8.26-SECURITY-REQUIREMENTS");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a checkout with no security scanner fails security testing, because a known weakness would reach a
        /// release untested.
        /// </summary>
        [Fact]
        public void SecurityTesting_FailsWithoutAScanner()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Api.cs.txt", "public class Api { public int Count { get; set; } }\n");

            ControlResult control = Find(root, "ISO27001-A.8.29-SECURITY-TESTING");

            Assert.Equal(ControlStatus.Fail, control.status);
            Assert.NotEmpty(control.Findings);
        }

        /// <summary>
        /// Proves that a configured security scanner passes security testing.
        /// </summary>
        [Fact]
        public void SecurityTesting_PassesOnAScannerConfiguration()
        {
            using TempRoot root = new TempRoot();
            root.Write(".github/workflows/codeql.yml", "name: codeql\non: pull_request\njobs:\n  analyze:\n    steps:\n      - uses: github/codeql-action/init@v3\n");
            root.Write("src/Api.cs.txt", "public class Api { public int Count { get; set; } }\n");

            ControlResult control = Find(root, "ISO27001-A.8.29-SECURITY-TESTING");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that the Statement of Applicability draft has one entry per catalog control with the Annex A reference
        /// and a justification, so a person has a complete statement to review rather than a partial one.
        /// </summary>
        [Fact]
        public void StatementOfApplicability_ListsOneEntryPerControl()
        {
            using TempRoot root = new TempRoot();
            root.Write("package.json", "{ \"name\": \"example-service\" }\n");
            ComplianceRun run = Iso27001Auditor.Audit(new CollectorContext(root.Path), "1.0.0");

            StatementOfApplicabilityDraft draft = StatementOfApplicabilityDraft.FromRun(run);

            Assert.Equal(Iso27001ControlCatalog.All.Count, draft.Entries.Count);
            Assert.Equal(root.Path, draft.RootPath);
            Assert.Equal("1.0.0", draft.ToolVersion);
            Assert.Equal(ComplianceRun.DisclaimerText, draft.Disclaimer);
            for (int i = 0; i < draft.Entries.Count; i++)
            {
                StatementOfApplicabilityEntry entry = draft.Entries[i];
                Assert.Equal(Iso27001ControlCatalog.All[i].Id, entry.ControlId);
                Assert.False(string.IsNullOrWhiteSpace(entry.Requirement));
                Assert.False(string.IsNullOrWhiteSpace(entry.Justification));
                Assert.False(string.IsNullOrWhiteSpace(entry.Status));
            }
        }

        /// <summary>
        /// Proves that the Markdown rendering carries the draft warning, the review table and every control id, so the
        /// document a person receives is the statement they are asked to approve.
        /// </summary>
        [Fact]
        public void StatementOfApplicability_MarkdownRendersEveryControl()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Health.cs.txt", "public class Health { public bool IsRunning { get; set; } }\n");
            ComplianceRun run = Iso27001Auditor.Audit(new CollectorContext(root.Path), "1.0.0");

            string markdown = StatementOfApplicabilityDraft.FromRun(run).ToMarkdown();

            Assert.Contains("# Statement of Applicability (draft)", markdown);
            Assert.Contains("not a certification", markdown);
            Assert.Contains("| Control | Annex A reference | Applicable | Status | Justification |", markdown);
            foreach (FrameworkControlDefinition definition in Iso27001ControlCatalog.All)
            {
                Assert.Contains(definition.Id, markdown);
            }
        }

        /// <summary>
        /// Proves that a control the run reported not applicable becomes an exclusion in the draft, with the reason in
        /// the justification, so a person knows exactly what must be justified before approval.
        /// </summary>
        [Fact]
        public void StatementOfApplicability_MarksANotApplicableControlAsAnExclusion()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Health.cs.txt", "public class Health { public bool IsRunning { get; set; } }\n");
            ComplianceRun run = Iso27001Auditor.Audit(new CollectorContext(root.Path), "1.0.0");

            StatementOfApplicabilityDraft draft = StatementOfApplicabilityDraft.FromRun(run);
            StatementOfApplicabilityEntry entry = FindEntry(draft, "ISO27001-A.5.12-CLASSIFICATION");

            Assert.Equal(ControlStatus.NotApplicable.ToString(), entry.Status);
            Assert.False(entry.applicable);
            Assert.False(string.IsNullOrWhiteSpace(entry.Justification));
        }

        /// <summary>
        /// Proves that an empty draft and an exclusion the run never reported are refused, so a hand-edited statement
        /// cannot claim a control is out of scope without the run showing it does not apply.
        /// </summary>
        [Fact]
        public void StatementOfApplicability_RejectsAnEmptyDraftAndAnUnsupportedExclusion()
        {
            Assert.Throws<InvalidOperationException>(() => new StatementOfApplicabilityDraft().Validate());

            StatementOfApplicabilityEntry entry = new StatementOfApplicabilityEntry
            {
                ControlId = "ISO27001-A.5.9-ASSET-INVENTORY",
                Requirement = "Annex A 5.9 inventory of information and other associated assets",
                Title = "Assets and data are inventoried and owned",
                applicable = false,
                Status = ControlStatus.Pass.ToString(),
                Justification = "Not needed here."
            };

            Assert.Throws<InvalidOperationException>(() => entry.Validate());
        }

        /// <summary>
        /// Proves that a Statement of Applicability is refused for another framework and for a missing run, so an SOC 2
        /// or HIPAA result can never be filed as an ISO/IEC 27001 statement.
        /// </summary>
        [Fact]
        public void StatementOfApplicability_RejectsAnotherFrameworkAndANullRun()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Health.cs.txt", "public class Health { public bool IsRunning { get; set; } }\n");
            ComplianceRun soc2 = Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0");

            Assert.Equal("run", Assert.Throws<ArgumentNullException>(
                () => StatementOfApplicabilityDraft.FromRun(NullArgument.Of<ComplianceRun>())).ParamName);
            Assert.Throws<InvalidOperationException>(() => StatementOfApplicabilityDraft.FromRun(soc2));
        }

        /// <summary>
        /// Audits a throwaway root and finds one control by id.
        /// </summary>
        /// <param name="root">The throwaway checkout.</param>
        /// <param name="controlId">The control id.</param>
        /// <returns>The control result.</returns>
        private static ControlResult Find(TempRoot root, string controlId)
        {
            ComplianceRun run = Iso27001Auditor.Audit(new CollectorContext(root.Path), "1.0.0");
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
        /// Finds one entry of a draft by control id.
        /// </summary>
        /// <param name="draft">The draft to search.</param>
        /// <param name="controlId">The control id.</param>
        /// <returns>The entry.</returns>
        private static StatementOfApplicabilityEntry FindEntry(StatementOfApplicabilityDraft draft, string controlId)
        {
            foreach (StatementOfApplicabilityEntry entry in draft.Entries)
            {
                if (string.Equals(entry.ControlId, controlId, StringComparison.Ordinal))
                {
                    return entry;
                }
            }

            throw new InvalidOperationException("The draft has no entry " + controlId + ".");
        }

        /// <summary>
        /// A throwaway checkout root, removed when the test finishes.
        /// </summary>
        private sealed class TempRoot : IDisposable
        {
            /// <summary>
            /// Creates the root.
            /// </summary>
            public TempRoot()
            {
                Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "aa-iso27001-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Path);
            }

            /// <summary>
            /// The root path.
            /// </summary>
            public string Path { get; }

            /// <summary>
            /// Removes the root.
            /// </summary>
            public void Dispose()
            {
                if (Directory.Exists(Path))
                {
                    Directory.Delete(Path, true);
                }
            }

            /// <summary>
            /// Writes a file under the root, creating its directory.
            /// </summary>
            /// <param name="relativePath">The file path relative to the root.</param>
            /// <param name="text">The contents.</param>
            public void Write(string relativePath, string text)
            {
                string path = System.IO.Path.Combine(Path, relativePath);
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
                File.WriteAllText(path, text);
            }
        }
    }
}
