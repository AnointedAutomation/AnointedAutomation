// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Tests for the license collector and the runner, including a collector that throws.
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
            Assert.Equal(ComplianceFramework.Soc2, collector.Framework);
            Assert.Equal(ControlStatus.Pass, result.status);
            Assert.Empty(result.Findings);
            Assert.Single(result.Evidence);
            Assert.NotNull(result.Evidence[0].FilePath);
            Assert.EndsWith("LICENSE.md", result.Evidence[0].FilePath!);
            Assert.Equal(0, result.Evidence[0].line);
            result.Validate();
        }

        [Fact]
        /// <summary>
        /// Verifies that a checkout without a license fails with one High finding and a human checklist.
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
            Assert.NotEmpty(result.HumanEvidenceChecklist);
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
            /// The framework this stub claims.
            /// </summary>
            public ComplianceFramework Framework => ComplianceFramework.Soc2;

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
