// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// Runs one framework's catalog with its collectors and validates the run, the same way for every framework so a new
    /// auditor cannot forget a step.
    /// </summary>
    internal static class FrameworkAudit
    {
        /// <summary>
        /// Runs the collectors and assembles the run.
        /// </summary>
        /// <param name="framework">The framework the run checks.</param>
        /// <param name="runId">The stable id of the run.</param>
        /// <param name="catalog">The catalog the collectors cover.</param>
        /// <param name="collectors">The collectors, in catalog order.</param>
        /// <param name="context">The checkout to inspect.</param>
        /// <param name="toolVersion">The version of the tool producing the run.</param>
        /// <returns>The validated run.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> or <paramref name="toolVersion"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="toolVersion"/> is empty.</exception>
        /// <exception cref="InvalidOperationException">The collectors do not cover the catalog exactly, or the run is not consistent.</exception>
        public static ComplianceRun Run(
            ComplianceFramework framework,
            string runId,
            IReadOnlyList<FrameworkControlDefinition> catalog,
            IReadOnlyList<IComplianceCollector> collectors,
            CollectorContext context,
            string toolVersion)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (toolVersion == null)
            {
                throw new ArgumentNullException(nameof(toolVersion));
            }

            if (toolVersion.Trim().Length == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(toolVersion), "A compliance audit needs a tool version.");
            }

            EnsureCoverage(catalog, collectors);

            ComplianceRun run = CollectorRunner.Run(framework, toolVersion, context, collectors);
            run.Id = runId;
            run.Validate();
            return run;
        }

        /// <summary>
        /// Throws when a collector is missing for a catalog control, a collector has no catalog control, or an id appears
        /// twice. This keeps a framework's documented controls and its results the same set.
        /// </summary>
        /// <param name="catalog">The catalog.</param>
        /// <param name="collectors">The collectors.</param>
        /// <exception cref="InvalidOperationException">The sets differ.</exception>
        private static void EnsureCoverage(IReadOnlyList<FrameworkControlDefinition> catalog, IReadOnlyList<IComplianceCollector> collectors)
        {
            HashSet<string> covered = new HashSet<string>(StringComparer.Ordinal);
            IComplianceCollector? collector = collectors.FirstOrDefault(collector => !covered.Add(collector.ControlId));
            if (collector != null)
            {
                throw new InvalidOperationException("More than one collector covers control " + collector.ControlId + ".");
            }

            if (covered.Count != catalog.Count)
            {
                throw new InvalidOperationException(
                    "The collectors cover " + covered.Count + " control(s) but the catalog holds " + catalog.Count + ".");
            }

            FrameworkControlDefinition? definition = catalog.FirstOrDefault(definition => !covered.Contains(definition.Id));
            if (definition != null)
            {
                throw new InvalidOperationException("No collector covers control " + definition.Id + ".");
            }
        }
    }
}
