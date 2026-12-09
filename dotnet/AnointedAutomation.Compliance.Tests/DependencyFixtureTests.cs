// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Guards the lodash pins in the shared framework fixtures. The manifests are static audit inputs that nothing
    /// installs, so a dependency bump of the gap fixture would erase the vulnerable-dependency scenario the framework
    /// tests rely on while leaving them passing for the wrong reason.
    /// </summary>
    public class DependencyFixtureTests
    {
        /// <summary>
        /// The gap fixture declares lodash 4.17.20, below the fixed version for CVE-2021-23337 in the embedded advisory
        /// data, so the dependency control fails with a finding naming the package, its version and the advisory. This
        /// proves the gap the fixture exists for is still a vulnerable dependency rather than the unrelated
        /// "no dependency scanner configured" finding.
        /// </summary>
        [Fact]
        public void GapsFixture_KeepsAVulnerableLodash_AndTheAuditReportsIt()
        {
            string root = FixturePath("gaps");
            Assert.Contains("\"lodash\": \"4.17.20\"", File.ReadAllText(Path.Combine(root, "package.json")), StringComparison.Ordinal);

            ControlResult result = Collect(root);

            Assert.Equal(ControlStatus.Fail, result.status);
            Finding finding = Assert.Single(result.Findings, item => item.Message.Contains("lodash", StringComparison.Ordinal));
            Assert.Equal("package.json", finding.FilePath);
            Assert.Contains("4.17.20", finding.Message, StringComparison.Ordinal);
            Assert.Contains("CVE-2021-23337", finding.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// The clean fixture declares lodash 4.18.1, at or above every lodash fixed version in the embedded advisory
        /// data, and its dependabot.yml counts as a configured scanner, so the dependency control passes with no
        /// finding. This proves the clean fixture keeps its "no failing control" guarantee without carrying a version
        /// any advisory flags.
        /// </summary>
        [Fact]
        public void CleanFixture_PinsAFixedLodash_AndTheAuditPassesIt()
        {
            string root = FixturePath("clean");
            Assert.Contains("\"lodash\": \"4.18.1\"", File.ReadAllText(Path.Combine(root, "package.json")), StringComparison.Ordinal);

            ControlResult result = Collect(root);

            Assert.Equal(ControlStatus.Pass, result.status);
            Assert.Empty(result.Findings);
        }

        /// <summary>
        /// Resolves a fixture directory copied next to the test assembly and fails when it is missing, so a broken copy
        /// step cannot turn these tests into a silent skip.
        /// </summary>
        /// <param name="name">The fixture directory name.</param>
        /// <returns>The full fixture path.</returns>
        private static string FixturePath(string name)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "frameworks", name);
            Assert.True(Directory.Exists(path), "The fixture is missing: " + path);
            return path;
        }

        /// <summary>
        /// Runs the shared dependency-vulnerability collector over a fixture checkout.
        /// </summary>
        /// <param name="root">The fixture path.</param>
        /// <returns>The control result.</returns>
        private static ControlResult Collect(string root)
        {
            SharedEvidenceScan scan = SharedEvidenceScan.Load(new CollectorContext(root));
            return new SharedDependencyVulnerabilityCollector(scan, Definition())
                .Collect(new CollectorContext(Path.GetTempPath()));
        }

        /// <summary>
        /// A definition the shared dependency collector can stamp on its result.
        /// </summary>
        /// <returns>The definition.</returns>
        private static FrameworkControlDefinition Definition()
        {
            return new FrameworkControlDefinition
            {
                Id = "TEST-DEPENDENCIES",
                Title = "Vulnerable dependencies",
                Requirement = "No known vulnerable dependency is in use.",
                Remediation = "Upgrade the dependency to a fixed version."
            };
        }
    }
}
