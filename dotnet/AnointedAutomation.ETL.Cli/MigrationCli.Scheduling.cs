// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using AnointedAutomation.Logging;
using AnointedAutomation.Scheduling;

namespace AnointedAutomation.ETL.Cli
{
    public static partial class MigrationCli
    {
        private static int Pause(string[] args, TextWriter stdout)
        {
            if (GetOption(args, RunIdOption, out string? runId) < 0 || string.IsNullOrWhiteSpace(runId))
            {
                throw new ArgumentException(RunIdRequiredMessage);
            }

            IJobStore store = CreateStore(GetStorePath(args));
            MigrationEngine engine = new MigrationEngine(store);
            MigrationJob job = engine.Cancel(runId);
            job.Status = MigrationJobStatus.Paused;
            job.UpdatedAt = DateTimeOffset.UtcNow;
            store.Save(job);
            stdout.WriteLine(JsonSerializer.Serialize(new { status = job.Status.ToString(), runId }));
            return ExitSuccess;
        }

        private static DateTime ReadAnchor(string[] args)
        {
            GetOption(args, "--anchor", out string? anchorText);
            DateTime anchor = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
            if (string.IsNullOrWhiteSpace(anchorText))
            {
                return anchor;
            }

            if (!DateTime.TryParse(anchorText, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out anchor))
            {
                throw new ArgumentException("Invalid anchor date-time.");
            }

            anchor = DateTime.SpecifyKind(anchor, DateTimeKind.Unspecified);
            return anchor;
        }

        private static RecurrenceFrequency ReadFrequency(string[] args)
        {
            GetOption(args, "--frequency", out string? frequencyText);
            RecurrenceFrequency frequency = RecurrenceFrequency.Daily;
            if (string.IsNullOrWhiteSpace(frequencyText))
            {
                return frequency;
            }

            if (!Enum.TryParse<RecurrenceFrequency>(frequencyText, true, out frequency))
            {
                throw new ArgumentException("Invalid frequency.");
            }

            return frequency;
        }

        private static int ReadInterval(string[] args)
        {
            GetOption(args, "--interval", out string? intervalText);
            int interval = 1;
            if (string.IsNullOrWhiteSpace(intervalText))
            {
                return interval;
            }

            if (!int.TryParse(intervalText, NumberStyles.None, CultureInfo.InvariantCulture, out interval) || interval <= 0)
            {
                throw new ArgumentException("--interval must be a positive integer.");
            }

            return interval;
        }

        private static long ReadMaxBytes(string[] args)
        {
            GetOption(args, "--max-bytes", out string? maxBytesText);
            long maxBytes = 0;
            if (string.IsNullOrWhiteSpace(maxBytesText))
            {
                return maxBytes;
            }

            if (!long.TryParse(maxBytesText, NumberStyles.None, CultureInfo.InvariantCulture, out maxBytes) || maxBytes < 0)
            {
                throw new ArgumentException("--max-bytes must be a non-negative integer.");
            }

            return maxBytes;
        }

        private static int ReadMaxRecords(string[] args)
        {
            GetOption(args, "--max-records", out string? maxRecordsText);
            int maxRecords = 0;
            if (string.IsNullOrWhiteSpace(maxRecordsText))
            {
                return maxRecords;
            }

            if (!int.TryParse(maxRecordsText, NumberStyles.None, CultureInfo.InvariantCulture, out maxRecords) || maxRecords < 0)
            {
                throw new ArgumentException("--max-records must be a non-negative integer.");
            }

            return maxRecords;
        }

        private static int ReadRetentionDays(string[] args)
        {
            GetOption(args, "--retention-days", out string? retentionText);
            int retentionDays = 0;
            if (string.IsNullOrWhiteSpace(retentionText))
            {
                return retentionDays;
            }

            if (!int.TryParse(retentionText, NumberStyles.None, CultureInfo.InvariantCulture, out retentionDays) || retentionDays < 0)
            {
                throw new ArgumentException("--retention-days must be a non-negative integer.");
            }

            return retentionDays;
        }

        private static int ReadRunQuota(string[] args)
        {
            GetOption(args, "--run-quota", out string? runQuotaText);
            int runQuota = 0;
            if (string.IsNullOrWhiteSpace(runQuotaText))
            {
                return runQuota;
            }

            if (!int.TryParse(runQuotaText, NumberStyles.None, CultureInfo.InvariantCulture, out runQuota) || runQuota < 0)
            {
                throw new ArgumentException("--run-quota must be a non-negative integer.");
            }

            return runQuota;
        }

        private static string ReadScheduleId(string[] args)
        {
            GetOption(args, "--schedule-id", out string? scheduleId);
            if (string.IsNullOrWhiteSpace(scheduleId))
            {
                scheduleId = Guid.NewGuid().ToString("N");
            }

            return scheduleId;
        }

        private static int ReadTimeoutSeconds(string[] args)
        {
            GetOption(args, "--timeout-seconds", out string? timeoutText);
            int timeoutSeconds = 0;
            if (string.IsNullOrWhiteSpace(timeoutText))
            {
                return timeoutSeconds;
            }

            if (!int.TryParse(timeoutText, NumberStyles.None, CultureInfo.InvariantCulture, out timeoutSeconds) || timeoutSeconds < 0)
            {
                throw new ArgumentException("--timeout-seconds must be a non-negative integer.");
            }

            return timeoutSeconds;
        }

        private static string ReadTimeZoneId(string[] args)
        {
            GetOption(args, "--time-zone", out string? timeZoneId);
            if (string.IsNullOrWhiteSpace(timeZoneId))
            {
                timeZoneId = TimeZoneInfo.Local.Id;
            }

            return timeZoneId;
        }

        private static int Revoke(string[] args, TextWriter stdout)
        {
            if (GetOption(args, "--schedule-id", out string? scheduleId) < 0 || string.IsNullOrWhiteSpace(scheduleId))
            {
                throw new ArgumentException("--schedule-id is required.");
            }

            string? storePathOption = GetStorePath(args);
            string storePath = string.IsNullOrWhiteSpace(storePathOption) ? DefaultStore() : storePathOption;
            string? directoryName = Path.GetDirectoryName(storePath);
            string parentDir = string.IsNullOrWhiteSpace(directoryName) ? storePath : directoryName;
            string scheduleDir = Path.Combine(parentDir, "schedules");
            IScheduleStore scheduleStore = new FileScheduleStore(scheduleDir);
            MigrationSchedule? schedule = scheduleStore.Load(scheduleId);
            if (schedule == null)
            {
                throw new InvalidOperationException("Unknown schedule id: " + scheduleId);
            }

            schedule.IsRevoked = true;
            schedule.IsPaused = true;
            schedule.NextOccurrence = null;
            scheduleStore.Save(schedule);
            stdout.WriteLine(JsonSerializer.Serialize(new { revoked = true, scheduleId }));
            return ExitSuccess;
        }

        private static int Schedule(string[] args, TextWriter stdout)
        {
            if (GetOption(args, PlanOption, out string? planPath) < 0 || string.IsNullOrWhiteSpace(planPath))
            {
                throw new ArgumentException(PlanRequiredMessage);
            }

            MigrationPlan plan = LoadPlan(planPath);
            plan.Validate();

            string scheduleId = ReadScheduleId(args);
            string timeZoneId = ReadTimeZoneId(args);
            RecurrenceFrequency frequency = ReadFrequency(args);
            int interval = ReadInterval(args);
            DateTime anchor = ReadAnchor(args);
            int maxRecords = ReadMaxRecords(args);
            long maxBytes = ReadMaxBytes(args);
            int runQuota = ReadRunQuota(args);
            int timeoutSeconds = ReadTimeoutSeconds(args);
            int retentionDays = ReadRetentionDays(args);

            GetOption(args, ApproveOption, out string? approvedDigest);
            if (string.IsNullOrWhiteSpace(approvedDigest))
            {
                approvedDigest = plan.ComputeDigest();
            }

            string? storePathOption = GetStorePath(args);
            string storePath = string.IsNullOrWhiteSpace(storePathOption) ? DefaultStore() : storePathOption;
            string? directoryName = Path.GetDirectoryName(storePath);
            string parentDir = string.IsNullOrWhiteSpace(directoryName) ? storePath : directoryName;
            string scheduleDir = Path.Combine(parentDir, "schedules");
            IScheduleStore scheduleStore = new FileScheduleStore(scheduleDir);

            MigrationSchedule schedule = new MigrationSchedule
            {
                ScheduleId = scheduleId,
                PlanPath = planPath,
                PlanDigest = plan.ComputeDigest(),
                ApprovedDigest = approvedDigest,
                ApprovedTarget = plan.TargetPath,
                ApprovedMode = plan.Mode,
                AnchorLocal = anchor,
                Frequency = frequency,
                Interval = interval,
                TimeZoneId = timeZoneId,
                MaxRecords = maxRecords,
                MaxBytes = maxBytes,
                RunQuota = runQuota,
                TimeoutSeconds = timeoutSeconds,
                RetentionDays = retentionDays,
            };

            schedule.NextOccurrence = schedule.ComputeNextOccurrence(DateTimeOffset.UtcNow);
            scheduleStore.Save(schedule);

            stdout.WriteLine(JsonSerializer.Serialize(new { scheduleId = schedule.ScheduleId, nextOccurrence = schedule.NextOccurrence }));
            return ExitSuccess;
        }
    }
}
