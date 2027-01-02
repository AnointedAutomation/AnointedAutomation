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
    /// Passes when a committed continuous integration configuration tests every change, and fails when the checkout has
    /// none.
    /// </summary>
    internal sealed class Soc2ContinuousIntegrationCollector : Soc2Collector
    {
        /// <summary>
        /// The markers that show the pipeline tests or builds the change.
        /// </summary>
        private static readonly string[] JobTokens = { "test", "build", "dotnet", "npm", "pytest", "mvn", "gradle" };

        /// <summary>
        /// The markers that show changes trigger the pipeline.
        /// </summary>
        private static readonly string[] TriggerTokens = { "pull_request", "merge_request", "on: push", "push:" };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public Soc2ContinuousIntegrationCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on a pipeline that runs on a change and tests it, and fails otherwise.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            foreach (ScannedFile file in Scan.Files)
            {
                string normalized = file.Path.Replace('\\', '/');
                string name = Path.GetFileName(normalized);
                bool pipeline = normalized.IndexOf(".github/workflows/", StringComparison.OrdinalIgnoreCase) >= 0
                    || string.Equals(name, ".gitlab-ci.yml", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(name, "azure-pipelines.yml", StringComparison.OrdinalIgnoreCase);
                if (!pipeline)
                {
                    continue;
                }

                string? trigger = FirstTokenIn(file, TriggerTokens);
                string? job = FirstTokenIn(file, JobTokens);
                if (trigger == null || job == null)
                {
                    continue;
                }

                Pass(
                    result,
                    "A pipeline runs on a change ('" + trigger + "') and tests or builds it ('" + job + "').",
                    file.Path,
                    file.LineOf(trigger));
                return;
            }

            Fail(result, AtFirstSource(
                FindingSeverity.High,
                "No continuous integration configuration was found, so no automated test or build runs before a change is merged."));
        }
    }
}
