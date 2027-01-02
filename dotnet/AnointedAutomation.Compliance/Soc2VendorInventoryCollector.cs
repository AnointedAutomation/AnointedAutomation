// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.AuditFindingLimits;
using static AnointedAutomation.Utility.Text.TextSegments;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Passes when the checkout holds a dependency manifest or lock file that inventories its third parties, and fails
    /// when it holds none.
    /// </summary>
    internal sealed class Soc2VendorInventoryCollector : Soc2Collector
    {
        /// <summary>
        /// The manifest and lock file names that inventory third-party dependencies.
        /// </summary>
        private static readonly string[] ManifestNames =
        {
            "package.json", "package-lock.json", "yarn.lock", "pnpm-lock.yaml", "requirements.txt", "pyproject.toml",
            "poetry.lock", "pipfile", "pipfile.lock", "go.mod", "go.sum", "gemfile", "gemfile.lock", "composer.json",
            "composer.lock", "podfile", "podfile.lock", "build.gradle", "pom.xml", "cargo.toml", "cargo.lock",
            "packages.lock.json", "directory.packages.props", "nuget.config"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public Soc2VendorInventoryCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on a manifest or lock file and fails when the checkout inventories nothing.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            string? manifestPath = Scan.Files.Select(file => file.Path).FirstOrDefault(path =>
                ManifestNames.Contains(Path.GetFileName(path), StringComparer.OrdinalIgnoreCase)
                || path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase));
            if (manifestPath != null)
            {
                Pass(result, "A dependency manifest or lock file inventories the checkout's third parties.", manifestPath, 1);
                return;
            }

            Fail(result, AtFirstSource(
                FindingSeverity.Medium,
                "No dependency manifest or lock file was found, so the checkout cannot show which third-party services and packages it relies on."));
        }
    }
}
