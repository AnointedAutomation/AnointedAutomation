// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using AnointedAutomation.Compliance.Cli;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Covers the in-process audit runner and its versioned contract: profiles, equivalence with the auditors and the
    /// command line, explicit non-success, paging, and what the result never carries.
    /// </summary>
    public class AuditRunnerTests
    {
        /// <summary>
        /// Every finished outcome/control-status pair that contradicts itself, for the serialization and reader tests.
        /// </summary>
        public static IEnumerable<object[]> ContradictoryResults => new List<object[]>
        {
            new object[] { AuditOutcome.Passed, ControlStatus.Fail },
            new object[] { AuditOutcome.Passed, ControlStatus.NeedsHumanEvidence },
            new object[] { AuditOutcome.ControlsFailed, ControlStatus.Pass },
            new object[] { AuditOutcome.ControlsFailed, ControlStatus.NeedsHumanEvidence },
            new object[] { AuditOutcome.NeedsHumanEvidence, ControlStatus.Fail },
            new object[] { AuditOutcome.NeedsHumanEvidence, ControlStatus.Pass }
        };

        /// <summary>
        /// Each profile and the fixture it runs against.
        /// </summary>
        public static IEnumerable<object[]> ProfileFixtures => new List<object[]>
        {
            new object[] { AuditProfiles.Soc2, "frameworks/gaps" },
            new object[] { AuditProfiles.Iso27001, "frameworks/gaps" },
            new object[] { AuditProfiles.Hipaa, "frameworks/gaps" },
            new object[] { AuditProfiles.Gdpr, "gdpr/gaps" },
            new object[] { AuditProfiles.AppStoreApple, "appstore/apple-gaps" },
            new object[] { AuditProfiles.AppStoreGoogle, "appstore/android-gaps" }
        };

        /// <summary>
        /// The CLI writes the same control ids and statuses as the runner for the same checkout.
        /// </summary>
        [Fact]
        public void Cli_AndRunner_ReturnEquivalentControls()
        {
            string json = Path.Combine(Path.GetTempPath(), "aa-runner-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                int exit = ComplianceCli.Run(new[] { "run", "--framework", "soc-2", "--path", Fixture("frameworks/gaps"), "--json", json, "--fail-on", "none" }, new StringWriter(), new StringWriter());
                Assert.Equal(0, exit);
                ComplianceRun cli = ComplianceJson.Deserialize(File.ReadAllText(json));
                AuditResult result = AuditRunner.Run(Request(AuditProfiles.Soc2, "frameworks/gaps"), CancellationToken.None);

                Assert.Equal(cli.Controls.Select(c => c.ControlId + "=" + c.status), result.Controls.Select(c => c.ControlId + "=" + c.status));
            }
            finally
            {
                File.Delete(json);
            }
        }

        /// <summary>
        /// A finding path that is absolute or climbs out of the checkout is refused before serialization.
        /// </summary>
        /// <param name="path">The path.</param>
        [Theory]
        [InlineData("/etc/passwd")]
        [InlineData("C:/secrets.txt")]
        [InlineData("../outside.cs")]
        [InlineData("src/../../outside.cs")]
        public void Finding_WithPathOutsideCheckout_FailsValidation(string path)
        {
            AuditFinding finding = new AuditFinding { ControlId = "C", RuleId = "R", FilePath = path, severity = FindingSeverity.High };

            Assert.Throws<InvalidOperationException>(() => finding.Validate());
        }

        /// <summary>
        /// A file-limit failure keeps its guidance and a single completion prefix, and the message carries no rooted
        /// path.
        /// </summary>
        [Fact]
        public void Incomplete_FileLimit_MentionsMaxFilesWithoutRootedPath()
        {
            using AuditTempRoot root = new AuditTempRoot();
            root.Write("src/a.cs", "x");
            root.Write("src/b.cs", "x");
            CollectorContext context = new CollectorContext(root.Path, new ScanOptions(new List<string>(), 1, ScanOptions.DefaultTextCacheBytes));
            Exception exception = ScanLimit.Exceeded(context);

            string error = AuditRunner.DescribeIncomplete(exception);

            Assert.Contains("--max-files", error, StringComparison.Ordinal);
            Assert.Equal(1, CountOccurrences(error, "The audit did not complete."));
            Assert.DoesNotContain(root.Path, error, StringComparison.Ordinal);
        }

        /// <summary>
        /// Any other incomplete failure keeps the safe description and never suggests the file limit, so the CLI does
        /// not send a user to the wrong option.
        /// </summary>
        [Fact]
        public void Incomplete_OtherFailure_DoesNotMentionMaxFiles()
        {
            string error = AuditRunner.DescribeIncomplete(new IOException("boom"));

            Assert.DoesNotContain("--max-files", error, StringComparison.Ordinal);
            Assert.Equal(1, CountOccurrences(error, "The audit did not complete."));
            Assert.DoesNotContain("boom", error, StringComparison.Ordinal);
        }

        /// <summary>
        /// Profiles have stable ids, resolve their aliases ignoring case, and refuse unknown names.
        /// </summary>
        [Fact]
        public void List_ProfilesHaveStableIdsAndAliases()
        {
            Assert.Equal(new[] { "soc2", "iso27001", "hipaa", "gdpr", "appstore-apple", "appstore-google" }, AuditProfiles.List().Select(p => p.Id));
            Assert.True(AuditProfiles.TryResolve("SOC-2", out AuditProfileInfo? soc2));
            Assert.Equal(AuditProfiles.Soc2, soc2!.Id);
            Assert.True(AuditProfiles.TryResolve("google-play", out AuditProfileInfo? google));
            Assert.Equal(ComplianceFramework.AppStores, google!.framework);
            Assert.False(AuditProfiles.TryResolve("pci", out _));
            Assert.False(AuditProfiles.TryResolve(null, out _));
        }

        /// <summary>
        /// Pages cover every finding once, in the same order on every run, and a cursor from another run is refused.
        /// </summary>
        [Fact]
        public void Page_IsStableAndComplete()
        {
            AuditResult first = AuditRunner.Run(Request(AuditProfiles.Soc2, "frameworks/gaps"), CancellationToken.None);
            AuditResult second = AuditRunner.Run(Request(AuditProfiles.Soc2, "frameworks/gaps"), CancellationToken.None);
            Assert.True(first.Findings.Count > 3);

            List<string> paged = new List<string>();
            string? cursor = null;
            do
            {
                AuditFindingPage page = first.Page(cursor, 3);
                Assert.Equal(first.RunId, page.RunId);
                Assert.Equal(first.Findings.Count, page.total);
                Assert.Contains(first.RunId, AuditContract.Serialize(page), StringComparison.Ordinal);
                paged.AddRange(page.Items.Select(Key));
                cursor = page.NextCursor;
            }
            while (cursor != null);

            Assert.Equal(first.Findings.Select(Key), paged);
            Assert.Equal(first.Findings.Select(Key), second.Findings.Select(Key));
            Assert.Throws<ArgumentException>(() => second.Page(first.RunId + ":3", 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => first.Page(null, 0));
        }

        /// <summary>
        /// A collector that fails on a file inside the checkout, and one whose error names rooted paths outside it,
        /// serialize with the type name and the relative path only, never a rooted path in either form.
        /// </summary>
        [Fact]
        public void Project_CollectorFailures_CarryNoRootedPath()
        {
            using AuditTempRoot root = new AuditTempRoot();
            CollectorContext context = new CollectorContext(root.Path);
            ComplianceRun run = CollectorRunner.Run(
                ComplianceFramework.Soc2,
                AuditRunner.ToolVersion,
                context,
                new IComplianceCollector[]
                {
                    new FailingCollector("AA-INSIDE", new UnreadableFileException("src/Inside.cs")),
                    new FailingCollector("AA-OUTSIDE", new IOException("Denied: C:\\Users\\me\\secret.txt and /etc/shadow under " + root.Path))
                });
            AuditResult result = new AuditResult { RunId = "run-test", outcome = AuditOutcome.Incomplete, Error = "x" };

            AuditRunner.Project(result, run, new AuditRequest());
            string text = AuditContract.Serialize(result) + AuditContract.Serialize(result.Page(null, AuditContract.MaxPageSize));

            Assert.DoesNotContain("C:\\", text, StringComparison.Ordinal);
            Assert.DoesNotContain("C:\\\\", text, StringComparison.Ordinal);
            Assert.DoesNotContain("/etc/shadow", text, StringComparison.Ordinal);
            Assert.DoesNotContain(root.Path, text, StringComparison.Ordinal);
            AuditFinding inside = Assert.Single(result.Findings, f => string.Equals(f.ControlId, "AA-INSIDE", StringComparison.Ordinal));
            Assert.Equal("src/Inside.cs", inside.FilePath);
            Assert.Contains("UnreadableFileException", inside.Remediation, StringComparison.Ordinal);
            Assert.Equal(AuditRunner.CollectorFailedMessage, inside.Message);
            Assert.Contains(result.Findings, f => f.Remediation.Contains("IOException", StringComparison.Ordinal) && f.FilePath.Length == 0);
        }

        /// <summary>
        /// A canceled token stops the scan and the result is Canceled with no controls.
        /// </summary>
        [Fact]
        public void Run_Canceled_ReturnsCanceledWithNoControls()
        {
            using CancellationTokenSource source = new CancellationTokenSource();
            source.Cancel();

            AuditResult result = AuditRunner.Run(Request(AuditProfiles.Soc2, "frameworks/gaps"), source.Token);

            Assert.Equal(AuditOutcome.Canceled, result.outcome);
            Assert.Empty(result.Controls);
            Assert.NotNull(result.Error);
        }

        /// <summary>
        /// Every profile runs, matches its auditor control for control, and returns the artifacts it lists.
        /// </summary>
        /// <param name="profile">The profile id.</param>
        /// <param name="fixture">The fixture folder.</param>
        [Theory]
        [MemberData(nameof(ProfileFixtures))]
        public void Run_EachProfile_MatchesItsAuditor(string profile, string fixture)
        {
            AuditRequest request = Request(profile, fixture);
            request.includeArtifacts = true;

            AuditResult result = AuditRunner.Run(request, CancellationToken.None);

            ComplianceRun direct = Direct(profile, fixture);
            Assert.Equal(direct.Controls.Select(c => c.ControlId + "=" + c.status), result.Controls.Select(c => c.ControlId + "=" + c.status));
            Assert.Equal(direct.framework, result.framework);
            Assert.Equal(profile, result.Profile);
            Assert.Equal(AuditContract.Version, result.ContractVersion);
            Assert.NotEqual(AuditOutcome.Passed, result.outcome);
            Assert.Equal(direct.Controls.Sum(c => c.Findings.Count), result.Findings.Count);
            AuditProfiles.TryResolve(profile, out AuditProfileInfo? info);
            Assert.Equal(info!.Artifacts.OrderBy(a => a, StringComparer.Ordinal), result.Artifacts.Keys);
        }

        /// <summary>
        /// Bad requests are refused before any file is read.
        /// </summary>
        [Fact]
        public void Run_InvalidRequests_AreRefused()
        {
            AuditRequest unknown = Request("pci", "frameworks/gaps");
            AuditRequest missing = Request(AuditProfiles.Soc2, "frameworks/gaps");
            missing.RootPath = Path.Combine(Path.GetTempPath(), "aa-missing-" + Guid.NewGuid().ToString("N"));
            AuditRequest noFiles = Request(AuditProfiles.Soc2, "frameworks/gaps");
            noFiles.maxFiles = 0;
            AuditRequest badGlob = Request(AuditProfiles.Soc2, "frameworks/gaps");
            badGlob.ExcludePatterns.Add(string.Empty);

            foreach (AuditRequest request in new[] { unknown, missing, noFiles, badGlob })
            {
                AuditResult result = AuditRunner.Run(request, CancellationToken.None);
                Assert.Equal(AuditOutcome.InvalidRequest, result.outcome);
                Assert.Empty(result.Controls);
                Assert.Null(result.Scope);
                Assert.Contains("InvalidRequest", AuditContract.Serialize(result), StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// A checkout over the file limit is Incomplete, never a pass, and reports no controls.
        /// </summary>
        [Fact]
        public void Run_OverFileLimit_IsIncomplete()
        {
            AuditRequest request = Request(AuditProfiles.Soc2, "frameworks/gaps");
            request.maxFiles = 1;

            AuditResult result = AuditRunner.Run(request, CancellationToken.None);

            Assert.Equal(AuditOutcome.Incomplete, result.outcome);
            Assert.Empty(result.Controls);
            Assert.NotNull(result.Error);
            Assert.DoesNotContain(request.RootPath, AuditContract.Serialize(result), StringComparison.Ordinal);
        }

        /// <summary>
        /// A baseline lists only the failing controls it did not already know.
        /// </summary>
        [Fact]
        public void Run_WithBaseline_ListsOnlyNewFailures()
        {
            AuditResult first = AuditRunner.Run(Request(AuditProfiles.Soc2, "frameworks/gaps"), CancellationToken.None);
            List<string> failing = first.Controls.Where(c => c.status == ControlStatus.Fail).Select(c => c.ControlId).ToList();
            Assert.NotEmpty(failing);

            AuditRequest request = Request(AuditProfiles.Soc2, "frameworks/gaps");
            request.BaselineFailingControls = failing.Skip(1).ToList();
            AuditResult second = AuditRunner.Run(request, CancellationToken.None);

            Assert.Equal(new[] { failing[0] }, second.NewFailingControls);
            Assert.Null(first.NewFailingControls);
        }

        /// <summary>
        /// Every self-contradictory result is refused by Serialize and by DeserializeResult, not only by Validate.
        /// </summary>
        /// <param name="outcome">The contradictory outcome.</param>
        /// <param name="status">The control status that contradicts it.</param>
        [Theory]
        [MemberData(nameof(ContradictoryResults))]
        public void Serialize_And_DeserializeResult_RefuseContradictions(AuditOutcome outcome, ControlStatus status)
        {
            AuditResult contradictory = FinishedResult(outcome, new AuditControlSummary
            {
                ControlId = "C1",
                Title = "Contradiction",
                status = status,
                HumanEvidenceChecklist = status == ControlStatus.NeedsHumanEvidence ? new List<string> { "Signed review" } : new List<string>()
            });

            Assert.Throws<InvalidOperationException>(() => AuditContract.Serialize(contradictory));

            string json = JsonForOutcome(outcome, status);
            Assert.Throws<InvalidOperationException>(() => AuditContract.DeserializeResult(json));
        }

        /// <summary>
        /// The serialized result and its pages hold no secret value and no absolute path to the checkout.
        /// </summary>
        [Fact]
        public void Serialize_CarriesNoSecretValueOrAbsolutePath()
        {
            // Built at run time so the source holds no credential-shaped literal.
            string secret = "sk" + "_live_" + "51HxQyZ8kTq3vR7mN2pL9wB4c";
            using AuditTempRoot root = new AuditTempRoot();
            root.Write("src/Payments.cs", "public class Payments { private const string ApiKey = \"" + secret + "\"; }");
            root.Write("appsettings.json", "{ \"Stripe\": { \"SecretKey\": \"" + secret + "\" } }");
            AuditRequest request = new AuditRequest { Profile = AuditProfiles.Soc2, RootPath = root.Path };

            AuditResult result = AuditRunner.Run(request, CancellationToken.None);

            string text = AuditContract.Serialize(result) + AuditContract.Serialize(result.Page(null, AuditContract.MaxPageSize));
            Assert.DoesNotContain(secret, text, StringComparison.Ordinal);
            Assert.DoesNotContain(root.Path, text, StringComparison.Ordinal);
            Assert.Empty(result.Artifacts);
            Assert.Contains(result.Findings, f => f.FilePath.Length > 0);
        }

        /// <summary>
        /// Human-evidence controls stay distinct, and scope, statuses and disclaimer survive a JSON round trip.
        /// </summary>
        [Fact]
        public void Serialize_RoundTrip_KeepsScopeDisclaimerAndHumanEvidence()
        {
            AuditResult result = AuditRunner.Run(Request(AuditProfiles.Iso27001, "frameworks/clean"), CancellationToken.None);
            Assert.True(result.Counts["NeedsHumanEvidence"] > 0);
            Assert.All(result.Controls.Where(c => c.status == ControlStatus.NeedsHumanEvidence), c => Assert.NotEmpty(c.HumanEvidenceChecklist));

            AuditResult back = AuditContract.DeserializeResult(AuditContract.Serialize(result));

            Assert.Equal(result.outcome, back.outcome);
            Assert.Equal(ComplianceRun.DisclaimerText, back.Disclaimer);
            Assert.Equal(result.Scope!.maxScannedFiles, back.Scope!.maxScannedFiles);
            Assert.Equal(result.Scope.ExcludePatterns, back.Scope.ExcludePatterns);
            Assert.Equal(result.Controls.Select(c => c.status), back.Controls.Select(c => c.status));
            Assert.Equal(result.Counts, back.Counts);
        }

        /// <summary>
        /// A finished result whose outcome says ControlsFailed but no control fails contradicts itself, and validation
        /// refuses it instead of reporting a failure that never happened.
        /// </summary>
        [Fact]
        public void Validate_OutcomeControlsFailedButNoControlFails_Throws()
        {
            AuditResult result = FinishedResult(AuditOutcome.ControlsFailed, new AuditControlSummary
            {
                ControlId = "C1",
                Title = "Passing control",
                status = ControlStatus.Pass
            });

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => result.Validate());
            Assert.Contains("does not follow from its controls", exception.Message);
        }

        /// <summary>
        /// A finished result whose outcome says ControlsFailed but only a control needs human evidence contradicts
        /// itself, because no control actually failed.
        /// </summary>
        [Fact]
        public void Validate_OutcomeControlsFailedButOnlyHumanEvidence_Throws()
        {
            AuditResult result = FinishedResult(AuditOutcome.ControlsFailed, new AuditControlSummary
            {
                ControlId = "C1",
                Title = "Awaiting evidence",
                status = ControlStatus.NeedsHumanEvidence,
                HumanEvidenceChecklist = new List<string> { "Signed review" }
            });

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => result.Validate());
            Assert.Contains("does not follow from its controls", exception.Message);
        }

        /// <summary>
        /// Results whose outcome matches their controls validate cleanly: a pass, a failure and a human-evidence
        /// verdict each pair with the outcome they require.
        /// </summary>
        [Fact]
        public void Validate_OutcomeMatchesControls_DoesNotThrow()
        {
            FinishedResult(AuditOutcome.Passed, new AuditControlSummary
            {
                ControlId = "C1", Title = "Pass", status = ControlStatus.Pass
            }).Validate();

            FinishedResult(AuditOutcome.ControlsFailed, new AuditControlSummary
            {
                ControlId = "C1", Title = "Fail", status = ControlStatus.Fail
            }).Validate();

            FinishedResult(AuditOutcome.NeedsHumanEvidence, new AuditControlSummary
            {
                ControlId = "C1", Title = "Evidence", status = ControlStatus.NeedsHumanEvidence,
                HumanEvidenceChecklist = new List<string> { "Signed review" }
            }).Validate();
        }

        /// <summary>
        /// A finished result whose outcome says NeedsHumanEvidence but a control fails contradicts itself, because a
        /// failure outranks the human-evidence verdict.
        /// </summary>
        [Fact]
        public void Validate_OutcomeNeedsHumanEvidenceButControlFails_Throws()
        {
            AuditResult result = FinishedResult(AuditOutcome.NeedsHumanEvidence, new AuditControlSummary
            {
                ControlId = "C1",
                Title = "Failing control",
                status = ControlStatus.Fail
            });

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => result.Validate());
            Assert.Contains("does not follow from its controls", exception.Message);
        }

        /// <summary>
        /// A finished result whose outcome says NeedsHumanEvidence but no control needs human evidence contradicts
        /// itself, and validation refuses it.
        /// </summary>
        [Fact]
        public void Validate_OutcomeNeedsHumanEvidenceButNothingNeedsEvidence_Throws()
        {
            AuditResult result = FinishedResult(AuditOutcome.NeedsHumanEvidence, new AuditControlSummary
            {
                ControlId = "C1",
                Title = "Passing control",
                status = ControlStatus.Pass
            });

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => result.Validate());
            Assert.Contains("does not follow from its controls", exception.Message);
        }

        /// <summary>
        /// A finished result whose outcome says NeedsHumanEvidence but a control fails contradicts itself, because a
        /// failure outranks the human-evidence verdict.
        /// </summary>
        [Fact]
        public void Validate_OutcomePassedButControlFails_Throws()
        {
            AuditResult result = FinishedResult(AuditOutcome.Passed, new AuditControlSummary
            {
                ControlId = "C1",
                Title = "Failing control",
                status = ControlStatus.Fail
            });

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => result.Validate());
            Assert.Contains("does not follow from its controls", exception.Message);
        }

        /// <summary>
        /// A finished result whose outcome says Passed but a control needs human evidence contradicts itself, because
        /// unreviewed evidence is not a pass.
        /// </summary>
        [Fact]
        public void Validate_OutcomePassedButControlNeedsHumanEvidence_Throws()
        {
            AuditResult result = FinishedResult(AuditOutcome.Passed, new AuditControlSummary
            {
                ControlId = "C1",
                Title = "Awaiting evidence",
                status = ControlStatus.NeedsHumanEvidence,
                HumanEvidenceChecklist = new List<string> { "Signed review" }
            });

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => result.Validate());
            Assert.Contains("does not follow from its controls", exception.Message);
        }

        private static int CountOccurrences(string text, string value)
        {
            int count = 0;
            int index = 0;
            while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += value.Length;
            }

            return count;
        }

        private static ComplianceRun Direct(string profile, string fixture)
        {
            CollectorContext context = new CollectorContext(Fixture(fixture));
            switch (profile)
            {
                case AuditProfiles.AppStoreApple:
                    return AppStoreAuditor.Audit(context, AuditRunner.ToolVersion).Apple;
                case AuditProfiles.AppStoreGoogle:
                    return AppStoreAuditor.Audit(context, AuditRunner.ToolVersion).Google;
                default:
                    AuditProfiles.TryResolve(profile, out AuditProfileInfo? info);
                    return AuditRunner.AuditFramework(info!.framework, context);
            }
        }

        private static AuditResult FinishedResult(AuditOutcome outcome, params AuditControlSummary[] controls)
        {
            return new AuditResult
            {
                RunId = "run-test",
                ContractVersion = AuditContract.Version,
                Disclaimer = ComplianceRun.DisclaimerText,
                outcome = outcome,
                Scope = new ScanScope { maxScannedFiles = 10 },
                Controls = new List<AuditControlSummary>(controls),
                Counts = new SortedDictionary<string, int>(StringComparer.Ordinal),
                Artifacts = new SortedDictionary<string, string>(StringComparer.Ordinal),
                Findings = new List<AuditFinding>(),
            };
        }

        private static string Fixture(string name)
        {
            return Path.Combine(AppContext.BaseDirectory, "Fixtures", name);
        }

        private static string JsonForOutcome(AuditOutcome outcome, ControlStatus status)
        {
            AuditControlSummary control = new AuditControlSummary
            {
                ControlId = "C1",
                Title = "Valid",
                status = status,
                HumanEvidenceChecklist = status == ControlStatus.NeedsHumanEvidence ? new List<string> { "Signed review" } : new List<string>()
            };
            AuditResult valid = FinishedResult(AuditResult.OutcomeFromControls(new[] { control }), control);
            JObject document = JObject.Parse(AuditContract.Serialize(valid));
            document["outcome"] = outcome.ToString();
            return document.ToString(Formatting.Indented);
        }

        private static string Key(AuditFinding finding)
        {
            return finding.ControlId + "|" + finding.RuleId + "|" + finding.FilePath + "|" + finding.line + "|" + finding.Message;
        }

        private static AuditRequest Request(string profile, string fixture)
        {
            return new AuditRequest { Profile = profile, RootPath = Fixture(fixture) };
        }

        private sealed class FailingCollector : IComplianceCollector
        {
            private readonly Exception error;

            public FailingCollector(string controlId, Exception error)
            {
                ControlId = controlId;
                this.error = error;
            }

            public string ControlId { get; }

            public ControlResult Collect(CollectorContext context)
            {
                throw error;
            }
        }
    }
}
