// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Tests for the license collector and the runner, including the runner's guards and failing collectors.
    /// </summary>
    public class CollectorTests : IDisposable
    {
        /// <summary>
        /// The throwaway checkout every test in this class builds.
        /// </summary>
        private readonly string Root;

        /// <summary>
        /// Creates a unique empty directory under the temp path.
        /// </summary>
        public CollectorTests()
        {
            Root = Path.Combine(Path.GetTempPath(), "aa-compliance-collector-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
        }

        /// <summary>
        /// A collector finishes without producing any result at all. The runner turns that hole into a failed control
        /// carrying one failure finding that names the collector, and the run stays valid. A missing answer must never
        /// be read as a pass, because a check that silently contributes nothing would let a gap in the audit disappear.
        /// </summary>
        [Fact]
        public void CollectorRunner_CollectorReturnsNull_RecordsFailure()
        {
            CollectorContext context = new CollectorContext(Root);
            List<IComplianceCollector> collectors = new List<IComplianceCollector>
            {
                new StubCollector("AA-TEST-NULL", NullArgument.Of<ControlResult>())
            };

            ComplianceRun run = CollectorRunner.Run(ComplianceFramework.Soc2, "1.0.0", context, collectors);

            Assert.Single(run.Controls);
            Assert.Equal("AA-TEST-NULL", run.Controls[0].ControlId);
            Assert.Equal(ControlStatus.Fail, run.Controls[0].status);
            Assert.Single(run.Controls[0].Findings);
            Assert.Equal("COLLECTOR-FAILED", run.Controls[0].Findings[0].RuleId);
            Assert.Equal("Collector AA-TEST-NULL returned no result.", run.Controls[0].Findings[0].Message);
            run.Validate();
        }

        /// <summary>
        /// A single collector throws while examining the checkout. Instead of stopping the scan, the runner records that
        /// control as failed, with one critical finding naming the failure rule and quoting the error, and the run still
        /// validates. One broken check must not take down a whole audit: the remaining checks still run, and the crash
        /// itself becomes a visible, serious result rather than an empty report.
        /// </summary>
        [Fact]
        public void CollectorRunner_CollectorThrows_RecordsFailure()
        {
            CollectorContext context = new CollectorContext(Root);
            List<IComplianceCollector> collectors = new List<IComplianceCollector> { new ThrowingCollector() };

            ComplianceRun run = CollectorRunner.Run(ComplianceFramework.Soc2, "1.0.0", context, collectors);

            Assert.Single(run.Controls);
            Assert.Equal("AA-TEST-THROW", run.Controls[0].ControlId);
            Assert.Equal(ControlStatus.Fail, run.Controls[0].status);
            Assert.Single(run.Controls[0].Findings);
            Assert.Equal("COLLECTOR-FAILED", run.Controls[0].Findings[0].RuleId);
            Assert.Equal(FindingSeverity.Critical, run.Controls[0].Findings[0].severity);
            Assert.Equal("The collector blew up.", run.Controls[0].Findings[0].Message);
            run.Validate();
        }

        /// <summary>
        /// A collector that reports no control identifier, whether absent, empty or only spaces, is placed second in the
        /// list behind a real one. The runner refuses the whole run before any collector executes and names slot one.
        /// Findings are traced back to their control by that identifier, so an unnamed control would produce evidence
        /// that cannot be matched to any requirement in the audit.
        /// </summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void CollectorRunner_CollectorWithoutControlId_ThrowsNamingIndex(string? controlId)
        {
            CollectorContext context = new CollectorContext(Root);
            List<IComplianceCollector> collectors = new List<IComplianceCollector>
            {
                new LicenseFilePresenceCollector(),
                new StubCollector(NullArgument.Text(controlId), new ControlResult { ControlId = "AA-TEST-STUB", status = ControlStatus.Pass })
            };

            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => CollectorRunner.Run(ComplianceFramework.Soc2, "1.0.0", context, collectors));

            Assert.Equal("collectors", exception.ParamName);
            Assert.Contains("index 1", exception.Message);
        }

        /// <summary>
        /// The runner is handed no collectors at all, alongside a framework and a valid context. It still produces a run
        /// with no controls that passes validation, instead of crashing or emitting a malformed report. A scan configured
        /// with the wrong set of checks must say "nothing was checked" clearly rather than fail in a way that looks like
        /// a compliance problem.
        /// </summary>
        [Fact]
        public void CollectorRunner_EmptyCollectors_ReturnsValidRunWithNoControls()
        {
            CollectorContext context = new CollectorContext(Root);
            List<IComplianceCollector> collectors = new List<IComplianceCollector>();

            ComplianceRun run = CollectorRunner.Run(ComplianceFramework.Soc2, "1.0.0", context, collectors);

            Assert.Empty(run.Controls);
            Assert.Equal(ComplianceFramework.Soc2, run.framework);
            run.Validate();
        }

        /// <summary>
        /// The list of collectors contains a real collector followed by an empty slot. The runner refuses the call,
        /// names the list argument and points at slot one, so the operator can find which entry is wrong. A gap in the
        /// list would otherwise either crash partway through a scan or quietly drop a control from the report.
        /// </summary>
        [Fact]
        public void CollectorRunner_NullCollectorEntry_Throws()
        {
            CollectorContext context = new CollectorContext(Root);
            List<IComplianceCollector> collectors = new List<IComplianceCollector> { new LicenseFilePresenceCollector(), NullArgument.Of<IComplianceCollector>() };

            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => CollectorRunner.Run(ComplianceFramework.Soc2, "1.0.0", context, collectors));

            Assert.Equal("collectors", exception.ParamName);
            Assert.Contains("index 1", exception.Message);
        }

        /// <summary>
        /// The runner is called with no list of collectors. It refuses the call and names the missing argument. A scan
        /// that silently ran with no checks would report a clean bill of health for a repository nothing had been
        /// examined in, which is the most dangerous failure a compliance tool can have.
        /// </summary>
        [Fact]
        public void CollectorRunner_NullCollectors_Throws()
        {
            CollectorContext context = new CollectorContext(Root);

            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => CollectorRunner.Run(ComplianceFramework.Soc2, "1.0.0", context, NullArgument.Of<IReadOnlyList<IComplianceCollector>>()));

            Assert.Equal("collectors", exception.ParamName);
        }

        /// <summary>
        /// The runner is called with no repository context. It refuses the call and names the missing argument instead of
        /// continuing with nothing to scan. Without that context a check could reach for the wrong folder or the whole
        /// file system, so the failure has to point straight at the mistake in the caller.
        /// </summary>
        [Fact]
        public void CollectorRunner_NullContext_Throws()
        {
            List<IComplianceCollector> collectors = new List<IComplianceCollector> { new LicenseFilePresenceCollector() };

            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => CollectorRunner.Run(ComplianceFramework.Soc2, "1.0.0", NullArgument.Of<CollectorContext>(), collectors));

            Assert.Equal("context", exception.ParamName);
        }

        /// <summary>
        /// The runner is called with no tool version. It refuses the call and names the missing argument, rather than
        /// starting a scan that would produce a report with no record of which version of the tool made it. An
        /// unattributable report is of little use when a customer or auditor asks how a result was produced.
        /// </summary>
        [Fact]
        public void CollectorRunner_NullToolVersion_Throws()
        {
            CollectorContext context = new CollectorContext(Root);
            List<IComplianceCollector> collectors = new List<IComplianceCollector> { new LicenseFilePresenceCollector() };

            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => CollectorRunner.Run(ComplianceFramework.Soc2, NullArgument.Of<string>(), context, collectors));

            Assert.Equal("toolVersion", exception.ParamName);
        }

        /// <summary>
        /// A licensed checkout is scanned through the runner with one collector, a framework, a tool version and a
        /// context. The run comes back with exactly that one control, the framework and root it was given, the same tool
        /// version, a finish time no earlier than the start, and it validates. This proves the wrapper around every
        /// control stamps the report correctly, which is what lets an auditor tell when and against what a scan ran.
        /// </summary>
        [Fact]
        public void CollectorRunner_RunsCollectorIntoValidRun()
        {
            File.WriteAllText(Path.Combine(Root, "LICENSE"), "MIT");
            CollectorContext context = new CollectorContext(Root);
            List<IComplianceCollector> collectors = new List<IComplianceCollector> { new LicenseFilePresenceCollector() };

            ComplianceRun run = CollectorRunner.Run(ComplianceFramework.Soc2, "1.0.0", context, collectors);

            Assert.Single(run.Controls);
            Assert.Equal(ComplianceFramework.Soc2, run.framework);
            Assert.Equal(context.RootPath, run.RootPath);
            Assert.Equal("1.0.0", run.ToolVersion);
            Assert.True(run.finishedAt >= run.startedAt);
            run.Validate();
        }

        /// <summary>
        /// Removes the throwaway checkout.
        /// </summary>
        public void Dispose()
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, true);
            }

            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// A checkout holding a single license file at its root is examined by the license control. The control passes
        /// with no findings, one piece of evidence that names that file and carries no line number, and the result
        /// survives its own validation. This is the finding every licensed repository depends on: it proves the
        /// repository is recorded as compliant, and that the licence itself is attached as the proof an auditor asks for.
        /// </summary>
        [Fact]
        public void LicenseCollector_LicenseFilePresent_Passes()
        {
            File.WriteAllText(Path.Combine(Root, "LICENSE.md"), "MIT");

            LicenseFilePresenceCollector collector = new LicenseFilePresenceCollector();
            ControlResult result = collector.Collect(new CollectorContext(Root));

            Assert.Equal("AA-DOC-LICENSE", collector.ControlId);
            Assert.Equal(ControlStatus.Pass, result.status);
            Assert.Empty(result.Findings);
            Assert.Single(result.Evidence);
            Assert.NotNull(result.Evidence[0].FilePath);
            Assert.EndsWith("LICENSE.md", result.Evidence[0].FilePath);
            Assert.Equal(0, result.Evidence[0].line);
            result.Validate();
        }

        /// <summary>
        /// The only license file in the repository sits in an ordinary subfolder such as a documentation directory. The
        /// control fails, with no evidence and one finding. The licence has to be where people and tools look for it at
        /// the top of the repository; a copy buried in a subfolder is easy to miss and does not state the project's terms
        /// where it matters.
        /// </summary>
        [Fact]
        public void LicenseCollector_LicenseInSubdirectory_Fails()
        {
            string nested = Path.Combine(Root, "docs");
            Directory.CreateDirectory(nested);
            File.WriteAllText(Path.Combine(nested, "LICENSE"), "MIT");

            ControlResult result = new LicenseFilePresenceCollector().Collect(new CollectorContext(Root));

            Assert.Equal(ControlStatus.Fail, result.status);
            Assert.Empty(result.Evidence);
            Assert.Single(result.Findings);
            result.Validate();
        }

        /// <summary>
        /// The only license file in the repository sits inside a downloaded dependency folder. The control fails rather
        /// than counting it. Licences of third-party packages say nothing about this repository's own terms, so
        /// accepting one would let any project claim compliance purely by installing dependencies.
        /// </summary>
        [Fact]
        public void LicenseCollector_LicenseOnlyUnderNodeModules_Fails()
        {
            string nested = Path.Combine(Root, "node_modules", "some-package");
            Directory.CreateDirectory(nested);
            File.WriteAllText(Path.Combine(nested, "LICENSE"), "MIT");

            ControlResult result = new LicenseFilePresenceCollector().Collect(new CollectorContext(Root));

            Assert.Equal(ControlStatus.Fail, result.status);
            Assert.Empty(result.Evidence);
            Assert.Single(result.Findings);
            Assert.Equal("AA-DOC-LICENSE", result.Findings[0].RuleId);
            Assert.Equal("No LICENSE file was found at the repository root.", result.Findings[0].Message);
            result.Validate();
        }

        /// <summary>
        /// A repository whose license file is spelled in lower case is examined. The control still passes, and the
        /// evidence quotes the spelling that is actually on disk rather than the capitalised name the collector looked
        /// for. Without this, a report could point reviewers at a file name that does not exist on the audited machine,
        /// and the same repository would read differently on case-sensitive and case-insensitive systems.
        /// </summary>
        [Fact]
        public void LicenseCollector_LowerCaseLicenseFile_PassesWithOnDiskNameAsEvidence()
        {
            File.WriteAllText(Path.Combine(Root, "license"), "MIT");

            ControlResult result = new LicenseFilePresenceCollector().Collect(new CollectorContext(Root));

            Assert.Equal(ControlStatus.Pass, result.status);
            Assert.Empty(result.Findings);
            Assert.Single(result.Evidence);
            Assert.Equal("license", result.Evidence[0].FilePath);
            Assert.NotEqual("LICENSE", result.Evidence[0].FilePath);
            result.Validate();
        }

        /// <summary>
        /// A repository with no license file anywhere is examined by the license control. It fails with no evidence, a
        /// single high-severity finding naming the rule and explaining that nothing was found at the root, plus one
        /// plain-language task telling a person what to do about it. Shipping code without a licence is a real legal
        /// exposure, so the scan must fail loudly and hand the owner a fix rather than a bare error code.
        /// </summary>
        [Fact]
        public void LicenseCollector_NoLicense_FailsWithFindingAndChecklist()
        {
            ControlResult result = new LicenseFilePresenceCollector().Collect(new CollectorContext(Root));

            Assert.Equal(ControlStatus.Fail, result.status);
            Assert.Empty(result.Evidence);
            Assert.Single(result.Findings);
            Assert.Equal("AA-DOC-LICENSE", result.Findings[0].RuleId);
            Assert.Equal(FindingSeverity.High, result.Findings[0].severity);
            Assert.Equal("No LICENSE file was found at the repository root.", result.Findings[0].Message);
            Assert.Single(result.HumanEvidenceChecklist);
            Assert.Equal("Choose a license and add it at the repository root.", result.HumanEvidenceChecklist[0]);
            result.Validate();
        }

        /// <summary>
        /// A collector with a chosen id and result, which may deliberately be null in a test.
        /// </summary>
        private sealed class StubCollector : IComplianceCollector
        {
            /// <summary>
            /// The result the stub returns.
            /// </summary>
            private readonly ControlResult _result;

            /// <summary>
            /// Creates a stub with a chosen id and result.
            /// </summary>
            /// <param name="controlId">The id the stub reports.</param>
            /// <param name="result">The result the stub returns; never validated before it is returned.</param>
            public StubCollector(string controlId, ControlResult result)
            {
                ControlId = controlId;
                _result = result;
            }

            /// <summary>
            /// The id the stub reports.
            /// </summary>
            public string ControlId { get; }

            /// <summary>
            /// Returns the chosen result.
            /// </summary>
            /// <param name="context">The checkout; unused.</param>
            /// <returns>The chosen result.</returns>
            public ControlResult Collect(CollectorContext context)
            {
                return _result;
            }
        }

        /// <summary>
        /// A collector that always throws, to prove the runner records the failure instead of propagating it.
        /// </summary>
        private sealed class ThrowingCollector : IComplianceCollector
        {
            /// <summary>
            /// The id the failed control carries.
            /// </summary>
            public string ControlId => "AA-TEST-THROW";

            /// <summary>
            /// Throws every time.
            /// </summary>
            /// <param name="context">The checkout; unused.</param>
            /// <returns>Never returns.</returns>
            /// <exception cref="InvalidOperationException">Always.</exception>
            public ControlResult Collect(CollectorContext context)
            {
                throw new InvalidOperationException("The collector blew up.");
            }
        }
    }
}
