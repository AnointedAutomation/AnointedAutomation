// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    internal static class ComplianceFixtures
    {
        /// <summary>
        /// Audits one fixture directory.
        /// </summary>
        /// <param name="name">The fixture directory name.</param>
        /// <returns>The readiness result.</returns>
        internal static AppStoreReadiness AuditFixture(string name)
        {
            string root = Path.Combine(AppContext.BaseDirectory, "Fixtures", "appstore", name);
            Assert.True(Directory.Exists(root), "The fixture is missing: " + root);
            return AppStoreAuditor.Audit(new CollectorContext(root), "1.0.0");
        }

        /// <summary>
        /// Gets the catalog for a framework.
        /// </summary>
        /// <param name="framework">The framework name.</param>
        /// <returns>The catalog.</returns>
        internal static IReadOnlyList<FrameworkControlDefinition> Catalog(string framework)
        {
            switch (framework)
            {
                case "soc2":
                    return Soc2ControlCatalog.All;
                case "iso27001":
                    return Iso27001ControlCatalog.All;
                case "hipaa":
                    return HipaaControlCatalog.All;
                default:
                    throw new ArgumentOutOfRangeException(nameof(framework), framework, "Unknown framework.");
            }
        }

        /// <summary>
        /// Finds one control in a run by id.
        /// </summary>
        /// <param name="run">The run to search.</param>
        /// <param name="controlId">The id to find.</param>
        /// <returns>The control.</returns>
        internal static ControlResult FindControl(ComplianceRun run, string controlId)
        {
            foreach (ControlResult control in run.Controls)
            {
                bool matches = string.Equals(control.ControlId, controlId, StringComparison.Ordinal);
                if (matches)
                {
                    return control;
                }
            }

            throw new InvalidOperationException("The run has no control " + controlId + ".");
        }

        /// <summary>
        /// Builds a minimal run that validates.
        /// </summary>
        /// <returns>A valid run with no controls.</returns>
        internal static ComplianceRun ValidRun()
        {
            return new ComplianceRun
            {
                Id = "run-1",
                framework = ComplianceFramework.Soc2,
                startedAt = new DateTimeOffset(2026, 12, 7, 11, 0, 0, TimeSpan.Zero),
                finishedAt = new DateTimeOffset(2026, 12, 7, 11, 5, 0, TimeSpan.Zero),
                RootPath = "/repo",
                ToolVersion = "1.0.0"
            };
        }
    }
}
