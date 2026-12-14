// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Unit tests for the HIPAA Security Rule controls that issue #714 maps to code and configuration checks. Each test
    /// builds a throwaway checkout so one control is proved on one pattern rather than on the shared fixture.
    /// </summary>
    public class HipaaTests
    {
        /// <summary>
        /// Proves that the auditor reports one result per control in the HIPAA catalog under the HIPAA framework, so the
        /// documented catalog, the skill and the run can never drift apart.
        /// </summary>
        [Fact]
        public void Audit_ReturnsOneResultPerCatalogControl()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Health.cs.txt", "public class Health { public bool IsRunning { get; set; } }\n");

            ComplianceRun run = HipaaAuditor.Audit(new CollectorContext(root.Path), "1.0.0");

            Assert.Equal(ComplianceFramework.Hipaa, run.framework);
            Assert.Equal("hipaa", run.Id);
            Assert.Equal(HipaaControlCatalog.All.Count, run.Controls.Count);
            Assert.True(HipaaControlCatalog.All.Count >= 24);
        }

        /// <summary>
        /// Proves that a connection string that authenticates as the default SQL Server administrator fails unique user
        /// identification at the line that declares it, because nothing in the log can then name a person.
        /// </summary>
        [Fact]
        public void UniqueUserIds_FailsOnASharedAccount()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Settings.cs.txt", "public class Settings\n{\n    private const string ConnectionString = \"Server=db;User ID=sa;Password=x;\";\n}\n");

            ControlResult control = Find(root, "HIPAA-164.312(a)(2)(i)-UNIQUE-USER-IDS");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/Settings.cs.txt", finding.FilePath);
            Assert.Equal(3, finding.line);
            Assert.Equal(control.ControlId, finding.RuleId);
            Assert.False(string.IsNullOrWhiteSpace(finding.Remediation));
        }

        /// <summary>
        /// Proves that a per-user identity passes unique user identification, so a service that names each account is
        /// not punished for using a database connection.
        /// </summary>
        [Fact]
        public void UniqueUserIds_PassesOnAnIndividualIdentity()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Session.cs.txt", "public class Session\n{\n    public string UserId { get; set; }\n}\n");

            Assert.Equal(ControlStatus.Pass, Find(root, "HIPAA-164.312(a)(2)(i)-UNIQUE-USER-IDS").status);
        }

        /// <summary>
        /// Proves that authentication configured with no credential verification fails person authentication, because
        /// naming an authentication scheme is not verifying who the person is.
        /// </summary>
        [Fact]
        public void PersonAuthentication_FailsWhenNothingVerifiesACredential()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Startup.cs.txt", "public class Startup\n{\n    public void Configure(IServiceCollection services)\n    {\n        services.AddAuthentication(\"Cookies\");\n    }\n}\n");

            ControlResult control = Find(root, "HIPAA-164.312(d)-PERSON-AUTHENTICATION");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/Startup.cs.txt", finding.FilePath);
            Assert.True(finding.line > 0);
        }

        /// <summary>
        /// Proves that a second factor passes person authentication and that a checkout that authenticates nothing is not
        /// applicable rather than a failure.
        /// </summary>
        [Fact]
        public void PersonAuthentication_PassesOnSecondFactorAndIgnoresAStatelessService()
        {
            using TempRoot verified = new TempRoot();
            verified.Write("src/Startup.cs.txt", "public class Startup\n{\n    public void Configure(IServiceCollection services)\n    {\n        services.AddAuthentication(\"Bearer\");\n        services.AddMfa(options => options.RequireTotp = true);\n    }\n}\n");
            Assert.Equal(ControlStatus.Pass, Find(verified, "HIPAA-164.312(d)-PERSON-AUTHENTICATION").status);

            using TempRoot stateless = new TempRoot();
            stateless.Write("src/Health.cs.txt", "public class Health { public bool IsRunning { get; set; } }\n");
            Assert.Equal(ControlStatus.NotApplicable, Find(stateless, "HIPAA-164.312(d)-PERSON-AUTHENTICATION").status);
        }

        /// <summary>
        /// Proves that a data store with no hash, HMAC, checksum or signature fails integrity at the store, because a
        /// changed record would go unnoticed.
        /// </summary>
        [Fact]
        public void Integrity_FailsOnAStoreWithoutAnIntegrityCheck()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Data.cs.txt", "public class AppDbContext : DbContext\n{\n    public DbSet<Patient> Patients { get; set; }\n}\n");

            ControlResult control = Find(root, "HIPAA-164.312(c)(1)-INTEGRITY");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/Data.cs.txt", finding.FilePath);
            Assert.True(finding.line > 0);
        }

        /// <summary>
        /// Proves that a hash passes integrity, and that a checkout with no data store is not applicable rather than a
        /// failure.
        /// </summary>
        [Fact]
        public void Integrity_PassesOnAHashAndIgnoresAStorelessService()
        {
            using TempRoot signed = new TempRoot();
            signed.Write("src/Records.cs.txt", "public class Records\n{\n    public string Hash(string value)\n    {\n        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));\n    }\n}\n");
            Assert.Equal(ControlStatus.Pass, Find(signed, "HIPAA-164.312(c)(1)-INTEGRITY").status);

            using TempRoot stateless = new TempRoot();
            stateless.Write("src/Health.cs.txt", "public class Health { public bool IsRunning { get; set; } }\n");
            Assert.Equal(ControlStatus.NotApplicable, Find(stateless, "HIPAA-164.312(c)(1)-INTEGRITY").status);
        }

        /// <summary>
        /// Proves that authentication configured with no idle timeout or token lifetime fails automatic logoff at the
        /// authentication call, because the session would never end on its own.
        /// </summary>
        [Fact]
        public void AutomaticLogoff_FailsWhenNoSessionExpires()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Startup.cs.txt", "public class Startup\n{\n    public void Configure(IServiceCollection services)\n    {\n        services.AddAuthentication(\"Cookies\");\n    }\n}\n");

            ControlResult control = Find(root, "HIPAA-164.312(a)(2)(iii)-AUTOMATIC-LOGOFF");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/Startup.cs.txt", finding.FilePath);
            Assert.True(finding.line > 0);
        }

        /// <summary>
        /// Proves that an idle timeout passes automatic logoff and that a checkout with no session is not applicable.
        /// </summary>
        [Fact]
        public void AutomaticLogoff_PassesOnAnIdleTimeoutAndIgnoresASessionlessService()
        {
            using TempRoot expiring = new TempRoot();
            expiring.Write("src/Startup.cs.txt", "public class Startup\n{\n    public void Configure(IServiceCollection services)\n    {\n        services.AddSession(options => options.IdleTimeout = TimeSpan.FromMinutes(15));\n    }\n}\n");
            Assert.Equal(ControlStatus.Pass, Find(expiring, "HIPAA-164.312(a)(2)(iii)-AUTOMATIC-LOGOFF").status);

            using TempRoot stateless = new TempRoot();
            stateless.Write("src/Health.cs.txt", "public class Health { public bool IsRunning { get; set; } }\n");
            Assert.Equal(ControlStatus.NotApplicable, Find(stateless, "HIPAA-164.312(a)(2)(iii)-AUTOMATIC-LOGOFF").status);
        }

        /// <summary>
        /// Proves that a log call whose structured placeholder is a PHI field fails the PHI-in-logs control at that line,
        /// because the log itself then holds protected health information.
        /// </summary>
        [Fact]
        public void PhiInLogs_FailsOnAPlaceholderThatCarriesPhi()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Audit.cs.txt", "public class PatientAudit\n{\n    public void Record(PatientRecord record)\n    {\n        logger.LogInformation(\"patient {Ssn}\", record.Ssn);\n    }\n}\n");

            ControlResult control = Find(root, "HIPAA-164.312(b)-PHI-IN-LOGS");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/Audit.cs.txt", finding.FilePath);
            Assert.Equal(5, finding.line);
        }

        /// <summary>
        /// Proves that a log call that names no PHI field passes, so an audit trail that records the actor and the event
        /// is not mistaken for a leak.
        /// </summary>
        [Fact]
        public void PhiInLogs_PassesWhenTheLogNamesNoPhiField()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Audit.cs.txt", "public class Audit\n{\n    public void Record(string actor)\n    {\n        logger.LogInformation(\"records read by {Actor}\", actor);\n    }\n}\n");

            Assert.Equal(ControlStatus.Pass, Find(root, "HIPAA-164.312(b)-PHI-IN-LOGS").status);
        }

        /// <summary>
        /// Proves that a model that declares an SSN with no protection marker fails PHI schema protection at the field,
        /// because nothing shows the field is encrypted, masked or kept out of logs.
        /// </summary>
        [Fact]
        public void PhiSchemas_FailsOnAnUnprotectedField()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/PatientRecord.cs.txt", "public class PatientRecord\n{\n    public string Ssn { get; set; }\n}\n");

            ControlResult control = Find(root, "HIPAA-PHI-SCHEMAS");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/PatientRecord.cs.txt", finding.FilePath);
            Assert.Equal(3, finding.line);
        }

        /// <summary>
        /// Proves that a PHI field with a protection marker passes, and that a checkout that declares no PHI field is not
        /// applicable rather than a pass.
        /// </summary>
        [Fact]
        public void PhiSchemas_PassesOnAProtectedFieldAndIgnoresAPhiFreeModel()
        {
            using TempRoot protectedRoot = new TempRoot();
            protectedRoot.Write("src/PatientRecord.cs.txt", "public class PatientRecord\n{\n    [ProtectedPersonalData]\n    public string Ssn { get; set; }\n}\n");
            Assert.Equal(ControlStatus.Pass, Find(protectedRoot, "HIPAA-PHI-SCHEMAS").status);

            using TempRoot plain = new TempRoot();
            plain.Write("src/Order.cs.txt", "public class Order\n{\n    public string Reference { get; set; }\n}\n");
            Assert.Equal(ControlStatus.NotApplicable, Find(plain, "HIPAA-PHI-SCHEMAS").status);
        }

        /// <summary>
        /// Proves that a query that reads every column of a patient table fails minimum necessary at the query, because
        /// it reads PHI the task does not need.
        /// </summary>
        [Fact]
        public void MinimumNecessary_FailsOnASelectStarPatientQuery()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Search.cs.txt", "public class Search\n{\n    public string All(string term)\n    {\n        return database.ExecuteQuery(\"select * from patients where name = '\" + term + \"'\");\n    }\n}\n");

            ControlResult control = Find(root, "HIPAA-164.502(b)-MINIMUM-NECESSARY");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/Search.cs.txt", finding.FilePath);
            Assert.Equal(5, finding.line);
        }

        /// <summary>
        /// Proves that a query that names its columns passes, and that a checkout with no PHI query is not applicable.
        /// </summary>
        [Fact]
        public void MinimumNecessary_PassesOnNamedColumnsAndIgnoresAQueryFreeService()
        {
            using TempRoot projecting = new TempRoot();
            projecting.Write("src/Records.cs.txt", "public class Records\n{\n    public string Find(string id)\n    {\n        return database.ExecuteQuery(\"select id, name from patient_records where id = @id\");\n    }\n}\n");
            Assert.Equal(ControlStatus.Pass, Find(projecting, "HIPAA-164.502(b)-MINIMUM-NECESSARY").status);

            using TempRoot plain = new TempRoot();
            plain.Write("src/Health.cs.txt", "public class Health { public bool IsRunning { get; set; } }\n");
            Assert.Equal(ControlStatus.NotApplicable, Find(plain, "HIPAA-164.502(b)-MINIMUM-NECESSARY").status);
        }

        /// <summary>
        /// Proves that the restore test always needs human evidence with a checklist, never a pass, and that the
        /// document a person supplies is recorded when the checkout mentions it.
        /// </summary>
        [Fact]
        public void RestoreTest_NeedsHumanEvidenceAndRecordsTheDocument()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Health.cs.txt", "public class Health { public bool IsRunning { get; set; } }\n");
            root.Write("docs/restore.md", "The restore test runs after every backup change.\n");

            ControlResult control = Find(root, "HIPAA-164.308(a)(7)(ii)(D)-RESTORE-TEST");

            Assert.Equal(ControlStatus.NeedsHumanEvidence, control.status);
            Assert.NotEmpty(control.HumanEvidenceChecklist);
            Assert.Empty(control.Findings);
            EvidenceItem document = Assert.Single(control.Evidence, item => string.Equals(item.Kind, "document", StringComparison.Ordinal));
            Assert.Equal("docs/restore.md", document.FilePath);
        }

        /// <summary>
        /// Proves that a test harness is never read as product code, so a test that proves the PHI log check cannot make
        /// a clean service fail it.
        /// </summary>
        [Fact]
        public void PhiInLogs_IgnoresTestHarnesses()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Health.cs.txt", "public class Health { public bool IsRunning { get; set; } }\n");
            root.Write("tests/PatientTests.cs.txt", "public class PatientTests\n{\n    public void Record(PatientRecord record)\n    {\n        logger.LogInformation(\"patient {Ssn}\", record.Ssn);\n    }\n}\n");

            ControlResult control = Find(root, "HIPAA-164.312(b)-PHI-IN-LOGS");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Audits a throwaway root and finds one control by id.
        /// </summary>
        /// <param name="root">The throwaway checkout.</param>
        /// <param name="controlId">The control id.</param>
        /// <returns>The control result.</returns>
        private static ControlResult Find(TempRoot root, string controlId)
        {
            ComplianceRun run = HipaaAuditor.Audit(new CollectorContext(root.Path), "1.0.0");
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
        /// A throwaway checkout root, removed when the test finishes.
        /// </summary>
        private sealed class TempRoot : IDisposable
        {
            /// <summary>
            /// Creates the root.
            /// </summary>
            public TempRoot()
            {
                Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "aa-hipaa-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Path);
            }

            /// <summary>
            /// The root path.
            /// </summary>
            public string Path { get; }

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
        }
    }
}
