// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;
using static AnointedAutomation.Utility.Text.TextSegments;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Checks that a scheduled job deletes personal data when its retention period ends.
    /// </summary>
    internal sealed class GdprRetentionJobCollector : GdprCollector
    {

        /// <summary>
        /// The words that show the removal runs on a schedule.
        /// </summary>
        private static readonly string[] ScheduleTokens = { "cron", "schedule", "backgroundservice", "ihostedservice", "timer", "quartz", "hangfire" };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        public GdprRetentionJobCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GDPR-RETENTION-JOBS";

        /// <summary>
        /// Reports a missing retention job, and a retention job with no scheduled trigger.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? job = FindRetentionJob(Scan.CodeFiles());
            if (job == null)
            {
                result.status = ControlStatus.Fail;
                result.Findings.Add(AtFirstPersonalData(
                    FindingSeverity.High,
                    "No source file deletes or anonymises personal data when its retention period ends."));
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
                result.status = ControlStatus.Partial;
                result.Findings.Add(InFile(
                    job.Path,
                    line,
                    FindingSeverity.Medium,
                    "Retention deletion exists but no scheduled trigger was found, so it runs only when something calls it."));
                return;
            }

            Pass(result, "A scheduled retention job deletes personal data when its retention period ends.", job.Path, line);
        }
    }
}
