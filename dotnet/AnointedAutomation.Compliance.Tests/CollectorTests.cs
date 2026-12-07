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
        /// Removes the throwaway checkout.
        /// </summary>
        public void Dispose()
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, true);
            }
        }

        [Fact]
        /// <summary>
        /// Verifies that a checkout with LICENSE.md passes with the file as its only evidence.
        /// </summary>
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

        [Fact]
        /// <summary>
        /// Verifies that a lower-case license file passes and that the evidence is the name on disk, not the
        /// requested name.
        /// </summary>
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

        [Fact]
        /// <summary>
        /// Verifies that a checkout without a license fails with one High finding, a human checklist and the
        /// root-only message.
        /// </summary>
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

        [Fact]
        /// <summary>
        /// Verifies that a LICENSE only under node_modules does not pass the root-only check.
        /// </summary>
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

        [Fact]
        /// <summary>
        /// Verifies that a LICENSE in any ordinary subdirectory does not pass the root-only check.
        /// </summary>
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

        [Fact]
        /// <summary>
        /// Verifies that the runner assembles one validated control and a sane time span.
        /// </summary>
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

        [Fact]
        /// <summary>
        /// Verifies that an empty collector list still produces a valid run.
        /// </summary>
        public void CollectorRunner_EmptyCollectors_ReturnsValidRunWithNoControls()
        {
            CollectorContext context = new CollectorContext(Root);
            List<IComplianceCollector> collectors = new List<IComplianceCollector>();

            ComplianceRun run = CollectorRunner.Run(ComplianceFramework.Soc2, "1.0.0", context, collectors);

            Assert.Empty(run.Controls);
            Assert.Equal(ComplianceFramework.Soc2, run.framework);
            run.Validate();
        }

        [Fact]
        /// <summary>
        /// Verifies that a null tool version is refused by parameter name.
        /// </summary>
        public void CollectorRunner_NullToolVersion_Throws()
        {
            CollectorContext context = new CollectorContext(Root);
            List<IComplianceCollector> collectors = new List<IComplianceCollector> { new LicenseFilePresenceCollector() };

            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => CollectorRunner.Run(ComplianceFramework.Soc2, null!, context, collectors));

            Assert.Equal("toolVersion", exception.ParamName);
        }

        [Fact]
        /// <summary>
        /// Verifies that a null context is refused by parameter name.
        /// </summary>
        public void CollectorRunner_NullContext_Throws()
        {
            List<IComplianceCollector> collectors = new List<IComplianceCollector> { new LicenseFilePresenceCollector() };

            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => CollectorRunner.Run(ComplianceFramework.Soc2, "1.0.0", null!, collectors));

            Assert.Equal("context", exception.ParamName);
        }

        [Fact]
        /// <summary>
        /// Verifies that a null collector list is refused by parameter name.
        /// </summary>
        public void CollectorRunner_NullCollectors_Throws()
        {
            CollectorContext context = new CollectorContext(Root);

            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => CollectorRunner.Run(ComplianceFramework.Soc2, "1.0.0", context, null!));

            Assert.Equal("collectors", exception.ParamName);
        }

        [Fact]
        /// <summary>
        /// Verifies that a null entry in the collector list is refused.
        /// </summary>
        public void CollectorRunner_NullCollectorEntry_Throws()
        {
            CollectorContext context = new CollectorContext(Root);
            List<IComplianceCollector> collectors = new List<IComplianceCollector> { new LicenseFilePresenceCollector(), null! };

            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => CollectorRunner.Run(ComplianceFramework.Soc2, "1.0.0", context, collectors));

            Assert.Equal("collectors", exception.ParamName);
            Assert.Contains("index 1", exception.Message);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        /// <summary>
        /// Verifies that a collector without a control id is refused before any collector runs, naming its index.
        /// </summary>
        public void CollectorRunner_CollectorWithoutControlId_ThrowsNamingIndex(string? controlId)
        {
            CollectorContext context = new CollectorContext(Root);
            List<IComplianceCollector> collectors = new List<IComplianceCollector>
            {
                new LicenseFilePresenceCollector(),
                new StubCollector(controlId!, new ControlResult { ControlId = "AA-TEST-STUB", status = ControlStatus.Pass })
            };

            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => CollectorRunner.Run(ComplianceFramework.Soc2, "1.0.0", context, collectors));

            Assert.Equal("collectors", exception.ParamName);
            Assert.Contains("index 1", exception.Message);
        }

        [Fact]
        /// <summary>
        /// Verifies that a collector that throws becomes a failed control with a COLLECTOR-FAILED finding.
        /// </summary>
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

        [Fact]
        /// <summary>
        /// Verifies that a collector returning null becomes a failed control instead of stopping the run.
        /// </summary>
        public void CollectorRunner_CollectorReturnsNull_RecordsFailure()
        {
            CollectorContext context = new CollectorContext(Root);
            List<IComplianceCollector> collectors = new List<IComplianceCollector>
            {
                new StubCollector("AA-TEST-NULL", null!)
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
    }
}
