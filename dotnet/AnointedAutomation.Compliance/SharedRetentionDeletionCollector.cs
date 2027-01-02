// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Passes when a scheduled job deletes data at the end of its retention period, reports Partial when the deletion
    /// exists without a schedule, and fails when nothing deletes it.
    /// </summary>
    internal sealed class SharedRetentionDeletionCollector : SharedCollector
    {

        /// <summary>
        /// The words that show the removal runs on a schedule.
        /// </summary>
        private static readonly string[] ScheduleTokens = { "cron", "schedule", "backgroundservice", "ihostedservice", "timer", "quartz", "hangfire", "jobscheduler" };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public SharedRetentionDeletionCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports a missing retention job, an unscheduled one, or a passing scheduled one.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? job = FindRetentionJob(Scan.CodeFiles());
            if (job == null)
            {
                Fail(result, At(
                    FindingSeverity.High,
                    "No source file deletes or anonymises data when its retention period ends."));
                return;
            }

            int line = job.LineOf("retention");
            if (line == 0)
            {
                line = job.LineOfAny(DeletionTokens);
            }

            bool scheduled = ScheduleTokens.Any(token => job.Contains(token));

            if (!scheduled)
            {
                Partial(result, InFile(
                    job.Path,
                    line,
                    FindingSeverity.Medium,
                    "Retention deletion exists but no scheduled trigger was found, so it runs only when something calls it."));
                return;
            }

            Pass(result, "A scheduled job deletes data when its retention period ends.", job.Path, line);
        }
    }
}
