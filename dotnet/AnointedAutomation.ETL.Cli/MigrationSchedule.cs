// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json.Serialization;
using AnointedAutomation.Logging;
using AnointedAutomation.Scheduling;

namespace AnointedAutomation.ETL.Cli
{
    /// <summary>A persisted schedule for a recurring migration run.</summary>
    public sealed class MigrationSchedule
    {
        /// <summary>Gets or sets the anchor local date-time of the recurrence.</summary>
        public DateTime AnchorLocal { get; set; }

        /// <summary>Gets or sets the approved digest bound to this schedule.</summary>
        public string ApprovedDigest { get; set; } = string.Empty;

        /// <summary>Gets or sets the approved mode bound to this schedule.</summary>
        public string ApprovedMode { get; set; } = string.Empty;

        /// <summary>Gets or sets the approved target path bound to this schedule.</summary>
        public string ApprovedTarget { get; set; } = string.Empty;

        /// <summary>Gets or sets the frequency (Daily, Weekly, Monthly).</summary>
        public RecurrenceFrequency Frequency { get; set; } = RecurrenceFrequency.Daily;

        /// <summary>Gets or sets the interval between occurrences.</summary>
        public int Interval { get; set; } = 1;

        /// <summary>Gets or sets whether the schedule is paused.</summary>
        public bool IsPaused { get; set; }

        /// <summary>Gets or sets whether the schedule is revoked.</summary>
        public bool IsRevoked { get; set; }

        /// <summary>Gets or sets the last run id.</summary>
        public string LastRunId { get; set; } = string.Empty;

        /// <summary>Gets or sets the maximum number of bytes per run.</summary>
        public long MaxBytes { get; set; }

        /// <summary>Gets or sets the maximum number of records per run.</summary>
        public int MaxRecords { get; set; }

        /// <summary>Gets or sets the next scheduled occurrence (UTC).</summary>
        public DateTimeOffset? NextOccurrence { get; set; }

        /// <summary>Gets or sets the plan digest.</summary>
        public string PlanDigest { get; set; } = string.Empty;

        /// <summary>Gets or sets the plan file path.</summary>
        public string PlanPath { get; set; } = string.Empty;

        /// <summary>Gets or sets the retention in days.</summary>
        public int RetentionDays { get; set; }

        /// <summary>Gets or sets the run quota (max runs per window).</summary>
        public int RunQuota { get; set; }

        /// <summary>Gets or sets the schedule id.</summary>
        public string ScheduleId { get; set; } = string.Empty;

        /// <summary>Gets or sets the run timeout in seconds.</summary>
        public int TimeoutSeconds { get; set; }

        /// <summary>Gets or sets the IANA time zone id for the schedule.</summary>
        public string TimeZoneId { get; set; } = string.Empty;

        /// <summary>Computes the next occurrence after the given instant.</summary>
        /// <param name="afterExclusive">The exclusive start instant.</param>
        /// <returns>The next occurrence, or null.</returns>
        public DateTimeOffset? ComputeNextOccurrence(DateTimeOffset afterExclusive)
        {
            RecurrenceRule? rule = this.ToRecurrenceRule();
            if (rule == null)
            {
                return null;
            }

            return RecurrenceCalculator.Next(rule, afterExclusive);
        }

        /// <summary>Builds a RecurrenceRule from this schedule.</summary>
        /// <returns>The rule, or null if invalid.</returns>
        public RecurrenceRule? ToRecurrenceRule()
        {
            if (string.IsNullOrWhiteSpace(this.TimeZoneId))
            {
                return null;
            }

            TimeZoneInfo? tz = null;
            try
            {
                tz = TimeZoneInfo.FindSystemTimeZoneById(this.TimeZoneId);
            }
            catch (TimeZoneNotFoundException ex)
            {
                LogMessage.Warning("MigrationSchedule: time zone not found.", ex);
                return null;
            }
            catch (InvalidTimeZoneException ex)
            {
                LogMessage.Warning("MigrationSchedule: invalid time zone.", ex);
                return null;
            }

            if (tz == null)
            {
                return null;
            }

            if (this.Frequency == RecurrenceFrequency.Unknown)
            {
                return null;
            }

            if (this.Interval <= 0)
            {
                return null;
            }

            return new RecurrenceRule(this.AnchorLocal, tz, this.Frequency, this.Interval);
        }
    }
}
