// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Exercises each shared evidence collector in isolation, so a framework control that maps to it cannot pass a gap
    /// or fail a compliant pattern through an accident of the fixture.
    /// </summary>
    public class SharedEvidenceCollectorTests
    {

        /// <summary>
        /// An endpoint with no authorization fails, the same endpoint with an authorization attribute passes, and a
        /// checkout with no endpoint is not applicable. This proves the access check needs both sides of the pair.
        /// </summary>
        [Fact]
        public void AccessControlCollector_RequiresAnEndpointAndAnAuthorization()
        {
            using TempRoot unguarded = new TempRoot();
            unguarded.Write("src/Api.cs.txt", "public class Api { [HttpGet(\"/records\")] public string Get() { return \"\"; } }\n");

            using TempRoot guarded = new TempRoot();
            guarded.Write("src/Api.cs.txt", "public class Api { [Authorize] [HttpGet(\"/records\")] public string Get() { return \"\"; } }\n");

            using TempRoot none = new TempRoot();
            none.Write("src/Worker.cs.txt", "public class Worker { public void Run() { } }\n");

            Assert.Equal(ControlStatus.Fail, Collect(new SharedAccessControlCollector(Scan(unguarded), TestDefinition())));
            Assert.Equal(ControlStatus.Pass, Collect(new SharedAccessControlCollector(Scan(guarded), TestDefinition())));
            Assert.Equal(ControlStatus.NotApplicable, Collect(new SharedAccessControlCollector(Scan(none), TestDefinition())));
        }

        /// <summary>
        /// The at-rest check is not applicable without a data store, fails when a store has no encryption setting and
        /// passes when one is configured. This proves the check does not punish a checkout that stores nothing.
        /// </summary>
        [Fact]
        public void AtRestCollector_UsesStoreAndEncryptionEvidence()
        {
            using TempRoot none = new TempRoot();
            none.Write("src/Service.cs.txt", "public class Service { public void Ping() { } }\n");

            using TempRoot store = new TempRoot();
            store.Write("src/Data.cs.txt", "public class Data { private DbContext context; private string connectionString; }\n");

            using TempRoot encrypted = new TempRoot();
            encrypted.Write("src/Data.cs.txt", "public class Data { private DbContext context; private string connectionString; private Aes cipher; }\n");

            Assert.Equal(ControlStatus.NotApplicable, Collect(new SharedEncryptionAtRestCollector(Scan(none), TestDefinition())));
            Assert.Equal(ControlStatus.Fail, Collect(new SharedEncryptionAtRestCollector(Scan(store), TestDefinition())));
            Assert.Equal(ControlStatus.Pass, Collect(new SharedEncryptionAtRestCollector(Scan(encrypted), TestDefinition())));
        }

        /// <summary>
        /// A file that only mentions audit has no trail, while a file that writes an audit event passes. This proves
        /// the check needs a write, not just the word.
        /// </summary>
        [Fact]
        public void AuditLoggingCollector_RequiresAnAuditWrite()
        {
            using TempRoot mention = new TempRoot();
            mention.Write("src/Docs.cs.txt", "public class Docs { private string topic = \"audit\"; }\n");

            using TempRoot write = new TempRoot();
            write.Write("src/Trail.cs.txt", "public class Trail { private AuditTrail auditLog; public void A() { auditLog.LogInformation(\"read\"); } }\n");

            Assert.Equal(ControlStatus.Fail, Collect(new SharedAuditLoggingCollector(Scan(mention), TestDefinition())));
            Assert.Equal(ControlStatus.Pass, Collect(new SharedAuditLoggingCollector(Scan(write), TestDefinition())));
        }

        /// <summary>
        /// With no backup mechanism in the checkout the backup control asks a person for the policy and the restore
        /// test, never a pass. This proves a managed backup outside the repository is not assumed.
        /// </summary>
        [Fact]
        public void BackupCollector_NeedsHumanEvidenceWithoutMechanism()
        {
            using TempRoot none = new TempRoot();
            none.Write("src/Service.cs.txt", "public class Service { public void Run() { } }\n");

            ControlResult result = CollectResult(new SharedBackupCollector(Scan(none), TestDefinition()));

            Assert.Equal(ControlStatus.NeedsHumanEvidence, result.status);
            Assert.NotEmpty(result.HumanEvidenceChecklist);
            Assert.Empty(result.Findings);
        }

        /// <summary>
        /// JSON keys and prefixed names are credentials too: a quoted key, an upper-case prefix and a camel-case prefix all
        /// fail, so the word boundary no longer hides <c>"Password": "..."</c>, <c>DB_PASSWORD = "..."</c> or
        /// <c>stripeApiKey = "..."</c>.
        /// </summary>
        [Theory]
        [InlineData("config/appsettings.json", "{ \"Password\": \"hunter2-real-secret\" }")]
        [InlineData("config/app.env", "DB_PASSWORD = \"hunter2-real-secret\"")]
        [InlineData("src/Payments.cs.txt", "private string stripeApiKey = \"sk_live_realvalue123\";")]
        public void CredentialCollector_FlagsQuotedAndPrefixedNames(string path, string text)
        {
            using TempRoot root = new TempRoot();
            root.Write(path, text + "\n");

            ControlResult result = CollectResult(new SharedCredentialCollector(Scan(root), TestDefinition()));

            Assert.Equal(ControlStatus.Fail, result.status);
            Assert.Single(result.Findings);
            Assert.DoesNotContain("hunter2", result.Findings[0].Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// The same credential-shaped literal sits in a test project's own file and in product source. Only the product
        /// one is reported. This proves the credential check skips a test harness by path, so a consumer repository no
        /// longer fails a SOC 2 or ISO/IEC 27001 control on its fixtures, while a real literal still fails.
        /// </summary>
        [Fact]
        public void CredentialCollector_IgnoresLiteralInTestsProject()
        {
            const string Literal = "public class Fixture { private string password = \"hunter2-real-secret\"; }\n";

            using TempRoot tests = new TempRoot();
            tests.Write("AnointedAutomation.API.Tests/Fixtures/SettingsFixture.cs", Literal);

            using TempRoot product = new TempRoot();
            product.Write("src/Settings.cs", Literal);

            Assert.Equal(ControlStatus.Pass, Collect(new SharedCredentialCollector(Scan(tests), TestDefinition())));

            ControlResult result = CollectResult(new SharedCredentialCollector(Scan(product), TestDefinition()));
            Assert.Equal(ControlStatus.Fail, result.status);
            Assert.Equal("src/Settings.cs", Assert.Single(result.Findings).FilePath);
        }
        /// <summary>
        /// A credential-shaped literal fails, while the same name read from the environment passes. This proves the
        /// check reads the value's shape, not the word "password".
        /// </summary>
        [Fact]
        public void CredentialCollector_RejectsLiteralAndAcceptsEnvironmentReference()
        {
            using TempRoot literal = new TempRoot();
            literal.Write("src/Settings.cs.txt", "public class Settings { private string password = \"hunter2-real-secret\"; }\n");

            using TempRoot reference = new TempRoot();
            reference.Write("src/Settings.cs.txt", "public class Settings { private string password = Environment.GetEnvironmentVariable(\"DB_PASSWORD\"); }\n");

            Assert.Equal(ControlStatus.Fail, Collect(new SharedCredentialCollector(Scan(literal), TestDefinition())));
            Assert.Equal(ControlStatus.Pass, Collect(new SharedCredentialCollector(Scan(reference), TestDefinition())));
        }

        /// <summary>
        /// A real secret that merely contains a placeholder word or a symbol is still reported, because a placeholder is
        /// matched as the whole value, not as a substring.
        /// </summary>
        [Theory]
        [InlineData("p4$sw0rd-Real-Value")]
        [InlineData("sk_live_sample4Real9Key")]
        [InlineData("nonexistent-but-real-Secret1")]
        [InlineData("a{b}c-real-secret-value")]
        public void CredentialCollector_SecretContainingAPlaceholderWord_StillFails(string value)
        {
            using TempRoot root = new TempRoot();
            root.Write("config/app.json", "{ \"password\": \"" + value + "\" }\n");

            Assert.Equal(ControlStatus.Fail, Collect(new SharedCredentialCollector(Scan(root), TestDefinition())));
        }

        /// <summary>
        /// Whole-value placeholders and environment references are not secrets.
        /// </summary>
        [Theory]
        [InlineData("${DB_PASSWORD}")]
        [InlineData("$DB_PASSWORD")]
        [InlineData("{{ vault.password }}")]
        [InlineData("<your password here>")]
        [InlineData("changeme")]
        [InlineData("your-api-key-here")]
        [InlineData("xxxxxxxxxxxx")]
        [InlineData("process.env.DB_PASSWORD")]
        public void CredentialCollector_WholeValuePlaceholder_Passes(string value)
        {
            using TempRoot root = new TempRoot();
            root.Write("config/app.json", "{ \"password\": \"" + value + "\" }\n");

            Assert.Equal(ControlStatus.Pass, Collect(new SharedCredentialCollector(Scan(root), TestDefinition())));
        }

        /// <summary>
        /// Personal data with no inventory fails, a complete inventory passes, and a checkout with neither is not
        /// applicable. This proves the inventory check links the fields in code to the declared records.
        /// </summary>
        [Fact]
        public void DataInventoryCollector_LinksCodeToInventory()
        {
            using TempRoot missing = new TempRoot();
            missing.Write("src/Patient.cs.txt", "public class Patient { public string Email { get; set; } }\n");

            using TempRoot complete = new TempRoot();
            complete.Write("src/Patient.cs.txt", "public class Patient { public string Email { get; set; } }\n");
            complete.Write("data-inventory.yaml", "personalData:\n  - field: patient.email\n    purpose: sign-in\n    retention: 12 months\n");

            using TempRoot none = new TempRoot();
            none.Write("src/Worker.cs.txt", "public class Worker { public void Run() { } }\n");

            Assert.Equal(ControlStatus.Fail, Collect(new SharedDataInventoryCollector(Scan(missing), TestDefinition())));
            Assert.Equal(ControlStatus.Pass, Collect(new SharedDataInventoryCollector(Scan(complete), TestDefinition())));
            Assert.Equal(ControlStatus.NotApplicable, Collect(new SharedDataInventoryCollector(Scan(none), TestDefinition())));
        }

        /// <summary>
        /// The only file that mentions personal data is a test project's own file, so the inventory check does not apply.
        /// This proves a test fixture no longer claims that the product handles data it never touches.
        /// </summary>
        [Fact]
        public void DataInventoryCollector_NotApplicable_WhenOnlyTestsMentionData()
        {
            using TempRoot root = new TempRoot();
            root.Write("AnointedAutomation.API.Tests/PatientTests.cs", "public class PatientTests { public string Email { get; set; } }\n");
            root.Write("src/Worker.cs", "public class Worker { public void Run() { } }\n");

            ControlResult result = CollectResult(new SharedDataInventoryCollector(Scan(root), TestDefinition()));

            Assert.Equal(ControlStatus.NotApplicable, result.status);
            Assert.Empty(result.Findings);
        }

        /// <summary>
        /// The local advisory data flags an old package, a fixed package with a configured scanner passes, and a
        /// checkout with no manifest is not applicable. This proves the check reads manifests and data, never a network
        /// service.
        /// </summary>
        [Fact]
        public void DependencyCollector_UsesLocalAdvisories()
        {
            using TempRoot vulnerable = new TempRoot();
            vulnerable.Write("package.json", "{\n  \"dependencies\": {\n    \"lodash\": \"4.17.20\"\n  }\n}\n");

            using TempRoot fixedVersion = new TempRoot();
            fixedVersion.Write("package.json", "{\n  \"dependencies\": {\n    \"lodash\": \"4.17.21\"\n  }\n}\n");
            fixedVersion.Write(".github/dependabot.yml", "version: 2\n");

            using TempRoot none = new TempRoot();
            none.Write("src/Worker.cs.txt", "public class Worker { public void Run() { } }\n");

            ControlResult flagged = CollectResult(new SharedDependencyVulnerabilityCollector(Scan(vulnerable), TestDefinition()));
            Assert.Equal(ControlStatus.Fail, flagged.status);
            Assert.Contains(flagged.Findings, finding => finding.Message.Contains("lodash", StringComparison.Ordinal));
            Assert.Equal(ControlStatus.Pass, Collect(new SharedDependencyVulnerabilityCollector(Scan(fixedVersion), TestDefinition())));
            Assert.Equal(ControlStatus.NotApplicable, Collect(new SharedDependencyVulnerabilityCollector(Scan(none), TestDefinition())));
        }

        /// <summary>
        /// The same plaintext http URL sits in a test project's own file and in product source. Only the product one is
        /// reported, so the transit check no longer fails on a test that calls a stub, while a real endpoint still does.
        /// A checkout whose only network call is in a test is not applicable, because the product makes none.
        /// </summary>
        [Fact]
        public void EncryptionInTransitCollector_IgnoresHttpUrlInTestsProject()
        {
            const string Plaintext = "public class Fixture { public string Url = \"http://records.partner-service.io/v1\"; }\n";

            using TempRoot tests = new TempRoot();
            tests.Write("AnointedAutomation.API.SearchEngine.Tests/EndToEndTests.cs", Plaintext);

            using TempRoot product = new TempRoot();
            product.Write("src/Client.cs", Plaintext);

            Assert.Equal(ControlStatus.NotApplicable, Collect(new SharedEncryptionInTransitCollector(Scan(tests), TestDefinition())));

            ControlResult result = CollectResult(new SharedEncryptionInTransitCollector(Scan(product), TestDefinition()));
            Assert.Equal(ControlStatus.Fail, result.status);
            Assert.Equal("src/Client.cs", Assert.Single(result.Findings).FilePath);
        }

        /// <summary>
        /// Product source makes a network call and only a test project's file mentions HTTPS, so the transit check
        /// fails on the product call. This proves TLS evidence is read from product source only: a stub's scheme in a
        /// fixture cannot pass a product endpoint that shows no TLS use of its own.
        /// </summary>
        [Fact]
        public void EncryptionInTransitCollector_IgnoresTlsEvidenceInTestsProject()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Client.cs", "public class Client { private HttpClient client; }\n");
            root.Write("AnointedAutomation.API.Tests/Stub.cs", "public class Stub { public string Url = \"https://records.partner-service.io/v1\"; }\n");

            ControlResult result = CollectResult(new SharedEncryptionInTransitCollector(Scan(root), TestDefinition()));

            Assert.Equal(ControlStatus.Fail, result.status);
            Assert.Equal("src/Client.cs", Assert.Single(result.Findings).FilePath);
        }

        /// <summary>
        /// The generic human evidence collector always reports NeedsHumanEvidence with the checklist it was given, even
        /// when a supporting file is found. This proves a found document is not turned into a pass.
        /// </summary>
        [Fact]
        public void HumanEvidenceCollector_AlwaysNeedsAHuman()
        {
            using TempRoot root = new TempRoot();
            root.Write("docs/incident-response.md", "The incident response plan is reviewed yearly.\n");

            FrameworkControlDefinition definition = TestDefinition();
            definition.NeedsHumanEvidence = true;
            ControlResult result = CollectResult(new HumanEvidenceCollector(
                Scan(root),
                definition,
                new[] { "incident response" },
                new[] { "Attach the current plan." }));

            Assert.Equal(ControlStatus.NeedsHumanEvidence, result.status);
            Assert.Single(result.HumanEvidenceChecklist);
            Assert.Empty(result.Findings);
        }

        /// <summary>
        /// Auditing this repository, the checkout that holds the compliance tool itself, produces no finding whose file
        /// is one of the tool's own sources, its command-line front end or its tests and fixtures. This is the
        /// regression test for the code-scanning alerts that the tool raised against its own detector pattern strings
        /// and fixtures; it runs every framework auditor, so all four prove the exclusion.
        /// </summary>
        [Fact]
        public void RepositoryAudit_ReportsNoFindingInTheComplianceToolItself()
        {
            string? root = FindRepositoryRoot();
            Assert.False(string.IsNullOrEmpty(root), "The repository root could not be found above " + AppContext.BaseDirectory + ".");

            CollectorContext context = new CollectorContext(root);
            List<ComplianceRun> runs = new List<ComplianceRun>
            {
                Soc2Auditor.Audit(context, "1.0.0"),
                Iso27001Auditor.Audit(context, "1.0.0"),
                HipaaAuditor.Audit(context, "1.0.0"),
                GdprAuditor.Audit(context, "1.0.0")
            };

            List<string> ownFindings = new List<string>();
            foreach (ComplianceRun run in runs)
            {
                foreach (ControlResult control in run.Controls)
                {
                    foreach (Finding finding in control.Findings)
                    {
                        bool isToolPath = IsComplianceToolPath(finding.FilePath);
                        if (isToolPath)
                        {
                            ownFindings.Add(control.ControlId + " at " + finding.FilePath + ":" + finding.line);
                        }
                    }
                }
            }

            Assert.Empty(ownFindings);
        }

        /// <summary>
        /// Retention deletion without a schedule is Partial, and the same deletion inside a background service passes.
        /// This proves an unscheduled cleanup is reported as a gap rather than as a working retention job.
        /// </summary>
        [Fact]
        public void RetentionCollector_ReportsPartialWithoutSchedule()
        {
            using TempRoot unscheduled = new TempRoot();
            unscheduled.Write("src/Cleanup.cs.txt", "public class Cleanup { public void DeleteExpired() { } } // retention\n");

            using TempRoot scheduled = new TempRoot();
            scheduled.Write("src/Cleanup.cs.txt", "public class Cleanup : BackgroundService { // retention\n public void DeleteExpired() { } }\n");

            Assert.Equal(ControlStatus.Partial, Collect(new SharedRetentionDeletionCollector(Scan(unscheduled), TestDefinition())));
            Assert.Equal(ControlStatus.Pass, Collect(new SharedRetentionDeletionCollector(Scan(scheduled), TestDefinition())));
        }

        /// <summary>
        /// A checkout with more files than the configured limit fails the run instead of auditing a partial read, and
        /// the error names both ways out.
        /// </summary>
        [Fact]
        public void Scan_MoreFilesThanTheLimit_Throws()
        {
            using TempRoot root = new TempRoot();
            for (int i = 0; i < 11; i++)
            {
                root.Write("src/f" + i + ".txt", "x");
            }

            CollectorContext context = new CollectorContext(root.Path, new ScanOptions(Array.Empty<string>(), 10, ScanOptions.DefaultTextCacheBytes));
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => SharedEvidenceScan.Load(context));
            Assert.Contains("partial evidence", exception.Message, StringComparison.Ordinal);
            Assert.Contains("--max-files", exception.Message, StringComparison.Ordinal);
            Assert.Contains("--exclude", exception.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// A checkout over the old fixed 4000 file limit scans under the default limit, so a large repository can be
        /// audited.
        /// </summary>
        [Fact]
        public void Scan_MoreThanFourThousandFiles_LoadsUnderTheDefaultLimit()
        {
            using TempRoot root = new TempRoot();
            for (int i = 0; i < 4001; i++)
            {
                root.Write("src/f" + i + ".txt", "x");
            }

            Assert.Equal(4001, Scan(root).Files.Count);
        }

        /// <summary>
        /// The same credential-shape literal sits in the auditor's own detector source and in its test fixture, where it
        /// is only an example, and in the checkout's own source, where it is real. Only the real one is reported. This
        /// proves the exclusion is path based, so the auditor's own detector strings and fixtures cannot become findings
        /// while every genuine detection still works.
        /// </summary>
        [Fact]
        public void Scan_ReportsACredentialOnlyOutsideTheAuditorsOwnPaths()
        {
            using TempRoot root = new TempRoot();
            string literal = "public class Settings { private string password = \"hunter2-real-secret\"; }\n";
            root.Write("dotnet/AnointedAutomation.Compliance/SharedEvidenceCollectors.cs.txt", literal);
            root.Write("dotnet/AnointedAutomation.Compliance.Tests/Fixtures/frameworks/gaps/src/Insecure.cs.txt", literal);
            root.Write("src/Settings.cs.txt", literal);

            ControlResult result = CollectResult(new SharedCredentialCollector(Scan(root), TestDefinition()));

            Assert.Equal(ControlStatus.Fail, result.status);
            Finding finding = Assert.Single(result.Findings);
            Assert.Equal("src/Settings.cs.txt", finding.FilePath);
        }

        /// <summary>
        /// The auditor's own package directory, command-line directory and test directory hold files the scan would
        /// otherwise read, including a fixture carrying the plaintext-http pattern. None of them is read, so no evidence
        /// can be drawn from the auditor's detector definitions or its fixtures. This proves the walk itself skips the
        /// tool's own tree rather than filtering findings after the fact.
        /// </summary>
        [Fact]
        public void Scan_SkipsTheAuditorsOwnSourcesAndFixtures()
        {
            using TempRoot root = new TempRoot();
            root.Write("dotnet/AnointedAutomation.Compliance/SharedEvidenceCollectors.cs.txt", "string plain = \"http://records.partner-service.io/v1\";\n");
            root.Write("dotnet/AnointedAutomation.Compliance.Cli/ComplianceCli.cs", "string plain = \"http://records.partner-service.io/v1\";\n");
            root.Write("dotnet/AnointedAutomation.Compliance.Tests/Fixtures/frameworks/gaps/src/Insecure.cs.txt", "string plain = \"http://records.partner-service.io/v1\";\n");
            root.Write("dotnet/AnointedAutomation.Compliance.Tests/SharedEvidenceCollectorTests.cs", "string plain = \"http://records.partner-service.io/v1\";\n");
            root.Write("src/Client.cs.txt", "public class Client { }\n");

            SharedEvidenceScan scan = Scan(root);

            Assert.DoesNotContain(scan.Files, file => IsComplianceToolPath(file.Path));
            Assert.Contains(scan.Files, file => string.Equals(file.Path, "src/Client.cs.txt", StringComparison.Ordinal));
            Assert.Single(scan.Files);
        }

        /// <summary>Scheme checks are not endpoints. Actual HTTP targets must still fail, even on the same line.</summary>
        [Theory]
        [InlineData("url.StartsWith(\"http://\", StringComparison.Ordinal)", ControlStatus.Pass)]
        [InlineData("agent.startsWith('http://')", ControlStatus.Pass)]
        [InlineData("agent.startsWith('http://') && send('http://records.partner-service.io')", ControlStatus.Fail)]
        [InlineData("send('http://' + host)", ControlStatus.Fail)]
        [InlineData("url.StartsWith(\"http://records.partner-service.io\")", ControlStatus.Fail)]
        public void TransitCollector_DistinguishesSchemeChecksFromEndpoints(string source, ControlStatus expected)
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Client.cs", "fetch(\"https://records.partner-service.io\");\n" + source);
            Assert.Equal(expected, Collect(new SharedEncryptionInTransitCollector(Scan(root), TestDefinition())));
        }

        /// <summary>
        /// A plaintext service endpoint fails and an HTTPS endpoint passes. This proves the TLS check reacts to the
        /// scheme of a real call rather than to the letters "http".
        /// </summary>
        [Fact]
        public void TransitCollector_RejectsPlaintextAndAcceptsHttps()
        {
            using TempRoot plaintext = new TempRoot();
            plaintext.Write("src/Client.cs.txt", "public class Client { public string Get() { return new HttpClient().GetStringAsync(\"http://records.partner-service.io/v1\"); } }\n");

            using TempRoot secure = new TempRoot();
            secure.Write("src/Client.cs.txt", "public class Client { public string Get() { return new HttpClient().GetStringAsync(\"https://records.partner-service.io/v1\"); } }\n");

            Assert.Equal(ControlStatus.Fail, Collect(new SharedEncryptionInTransitCollector(Scan(plaintext), TestDefinition())));
            Assert.Equal(ControlStatus.Pass, Collect(new SharedEncryptionInTransitCollector(Scan(secure), TestDefinition())));
        }

        /// <summary>
        /// Runs a collector over its scan and returns the status.
        /// </summary>
        /// <param name="collector">The collector.</param>
        /// <returns>The status.</returns>
        private static ControlStatus Collect(IComplianceCollector collector)
        {
            return CollectResult(collector).status;
        }

        /// <summary>
        /// Runs a collector over its scan and returns the result.
        /// </summary>
        /// <param name="collector">The collector.</param>
        /// <returns>The result.</returns>
        private static ControlResult CollectResult(IComplianceCollector collector)
        {
            return collector.Collect(new CollectorContext(Path.GetTempPath()));
        }

        /// <summary>
        /// Finds the repository root by walking up from the test output until a directory holding the solution and the
        /// compliance projects is reached.
        /// </summary>
        /// <returns>The full root path, or null when the test is not running inside the repository.</returns>
        private static string? FindRepositoryRoot()
        {
            DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "dotnet", "AnointedAutomation.sln"))
                    && Directory.Exists(Path.Combine(directory.FullName, "dotnet", "AnointedAutomation.Compliance")))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            return null;
        }

        /// <summary>
        /// Tells whether a repository relative path belongs to the compliance tool itself.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <returns>True when any path segment names the auditor package, its command-line front end or its tests.</returns>
        private static bool IsComplianceToolPath(string path)
        {
            foreach (string segment in path.Split('/'))
            {
                bool isComplianceSegment = string.Equals(segment, "AnointedAutomation.Compliance", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(segment, "AnointedAutomation.Compliance.Cli", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(segment, "AnointedAutomation.Compliance.Tests", StringComparison.OrdinalIgnoreCase);
                if (isComplianceSegment)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Builds a scan over a throwaway root.
        /// </summary>
        /// <param name="root">The root to scan.</param>
        /// <returns>The scan.</returns>
        private static SharedEvidenceScan Scan(TempRoot root)
        {
            return SharedEvidenceScan.Load(new CollectorContext(root.Path));
        }

        /// <summary>
        /// A definition a shared collector can stamp on its result.
        /// </summary>
        /// <returns>The definition.</returns>
        private static FrameworkControlDefinition TestDefinition()
        {
            return new FrameworkControlDefinition
            {
                Id = "TEST-CONTROL",
                Title = "Test control",
                Requirement = "Test requirement",
                Remediation = "Fix the test control."
            };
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
                Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "aa-shared-" + Guid.NewGuid().ToString("N"));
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
                string directory = Assert.IsType<string>(System.IO.Path.GetDirectoryName(path));
                Directory.CreateDirectory(directory);
                File.WriteAllText(path, text);
            }
        }
    }
}
