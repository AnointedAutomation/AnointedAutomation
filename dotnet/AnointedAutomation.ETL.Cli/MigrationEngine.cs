// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL.Cli
{
    /// <summary>The outcome of applying one source record to the target.</summary>
    internal enum ApplyOutcome
    {
        /// <summary>The record was written to the target.</summary>
        Written = 0,
        /// <summary>The record was skipped because its key already exists.</summary>
        Skipped = 1,
        /// <summary>The record has no usable target key.</summary>
        Rejected = 2,
    }

    /// <summary>
    /// The local migration engine shared by the CLI and the graphical client host. It reads a file
    /// source, validates records, and writes to a file-backed target database with idempotent keys.
    /// </summary>
    public sealed class MigrationEngine
    {
        private const string BackgroundJobFailedMessage = "MigrationEngine: background job failed.";
        private const string JobInterruptedByRestartMessage = "The job was interrupted by a process restart.";
        private const string JobInterruptedByShutdownMessage = "The job was interrupted by a shutdown.";
        private const string MarkJobTerminalFailedMessage = "MigrationEngine: could not mark a running job terminal.";
        private const string MigrationFailedMessage = "The migration failed.";
        private const string PlanDigestMismatchMessage = "The plan digest does not match the job.";
        private const string RecoverStaleJobFailedMessage = "MigrationEngine: could not recover a stale job.";
        private const string RunAlreadyActivePrefix = "The run is already active: ";
        private const string RunIdField = "runId";
        private const string StartJobFailedMessage = "MigrationEngine: could not start the job.";
        private static readonly TimeSpan GateWaitTimeout = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan ShutdownWaitTimeout = TimeSpan.FromSeconds(30);

        private readonly ConcurrentDictionary<string, Task> backgroundTasks = new ConcurrentDictionary<string, Task>();
        private readonly ConcurrentDictionary<string, CancellationTokenSource> cancellationSources = new ConcurrentDictionary<string, CancellationTokenSource>();
        private readonly SemaphoreSlim gate = new SemaphoreSlim(1, 1);
        private readonly SemaphoreSlim slots;
        private readonly IJobStore store;

        /// <summary>Creates an engine with the default limit of two concurrent jobs.</summary>
        /// <param name="store">The job store.</param>
        public MigrationEngine(IJobStore store)
            : this(store, 2)
        {
        }

        /// <summary>Creates an engine with a bound on concurrent jobs.</summary>
        /// <param name="store">The job store.</param>
        /// <param name="maxConcurrentJobs">The maximum number of concurrent jobs.</param>
        public MigrationEngine(IJobStore store, int maxConcurrentJobs)
        {
            if (store == null)
            {
                throw new ArgumentNullException(nameof(store));
            }

            if (maxConcurrentJobs <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxConcurrentJobs), "The concurrent job limit must be greater than zero.");
            }

            this.store = store;
            this.slots = new SemaphoreSlim(maxConcurrentJobs, maxConcurrentJobs);
            this.RecoverStaleJobs();
        }

        /// <summary>Applies a plan after explicit approval.</summary>
        /// <param name="plan">The plan.</param>
        /// <param name="approvedDigest">The approved plan digest.</param>
        /// <param name="approvedTarget">The approved target path.</param>
        /// <param name="approvedMode">The approved mode.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The job.</returns>
        public async Task<MigrationJob> ApplyAsync(AnointedAutomation.ETL.Recipes.MigrationPlan plan, string approvedDigest, string approvedTarget, string approvedMode, CancellationToken ct)
        {
            string runId = Guid.NewGuid().ToString("N");
            return await this.ApplyWithRunIdAsync(runId, plan, approvedDigest, approvedTarget, approvedMode, ct).ConfigureAwait(false);
        }

        /// <summary>Applies a plan using an existing run id.</summary>
        /// <param name="runId">The run id.</param>
        /// <param name="plan">The plan.</param>
        /// <param name="approvedDigest">The approved digest.</param>
        /// <param name="approvedTarget">The approved target.</param>
        /// <param name="approvedMode">The approved mode.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The job.</returns>
        public async Task<MigrationJob> ApplyWithRunIdAsync(string runId, AnointedAutomation.ETL.Recipes.MigrationPlan plan, string approvedDigest, string approvedTarget, string approvedMode, CancellationToken ct)
        {
            RunId.Validate(runId);
            ValidateApplyRequest(plan, approvedDigest, approvedTarget, approvedMode);
            string digest = plan.ComputeDigest();
            MigrationJob? existing = this.store.Load(runId);
            if (existing != null && !IsPending(existing.Status))
            {
                throw new InvalidOperationException("The run id already exists: " + runId);
            }

            if (existing != null && !string.Equals(existing.PlanDigest, digest, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(PlanDigestMismatchMessage);
            }

            CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
            if (!this.cancellationSources.TryAdd(runId, linked))
            {
                linked.Dispose();
                throw new InvalidOperationException(RunAlreadyActivePrefix + runId);
            }

            bool gateAcquired = false;
            try
            {
                await this.gate.WaitAsync(GateWaitTimeout, linked.Token).ConfigureAwait(false);
                gateAcquired = true;
                MigrationJob job = this.CreateRunningJob(runId, plan, existing);
                await this.RunAndMarkAsync(job, plan, job.LastProcessedIndex, linked.Token).ConfigureAwait(false);
                return job;
            }
            catch (TimeoutException ex)
            {
                LogMessage.Error("MigrationEngine: timed out waiting for another migration.", ex, (RunIdField, runId));
                throw new InvalidOperationException("Timed out waiting for another migration to finish.", ex);
            }
            finally
            {
                if (gateAcquired)
                {
                    this.gate.Release();
                }

                this.RemoveCancellation(runId);
            }
        }

        /// <summary>Cancels a job from any process and returns the job's current record.</summary>
        /// <param name="runId">The run id.</param>
        /// <returns>The job record after the request.</returns>
        public MigrationJob Cancel(string runId)
        {
            MigrationJob? job = this.store.Load(runId);
            if (job == null)
            {
                throw new InvalidOperationException("Unknown run id: " + runId);
            }

            if (job.Status == MigrationJobStatus.Completed
                || job.Status == MigrationJobStatus.Failed
                || job.Status == MigrationJobStatus.Cancelled)
            {
                return job;
            }

            if (this.cancellationSources.TryGetValue(runId, out CancellationTokenSource? cancellationTokenSource))
            {
                cancellationTokenSource.Cancel();
                MigrationJob? current = this.store.Load(runId);
                if (current == null)
                {
                    return job;
                }

                return current;
            }

            if (IsActive(job.Status))
            {
                this.store.RequestCancel(runId);
                return job;
            }

            job.Status = MigrationJobStatus.Cancelled;
            job.UpdatedAt = DateTimeOffset.UtcNow;
            this.store.Save(job);
            return job;
        }

        /// <summary>Computes the source checksum.</summary>
        /// <param name="path">The source path.</param>
        /// <returns>The hex checksum.</returns>
        public static string ComputeChecksum(string path)
        {
            using (FileStream stream = File.OpenRead(path))
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(stream);
                StringBuilder builder = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                {
                    builder.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
                }

                return builder.ToString();
            }
        }

        /// <summary>Runs a dry-run with zero target writes.</summary>
        /// <param name="plan">The plan.</param>
        /// <returns>The counts.</returns>
        public static MigrationCounts DryRun(AnointedAutomation.ETL.Recipes.MigrationPlan plan)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            plan.Validate();
            List<JsonObject> source = ReadSource(plan);
            TargetFile target = TargetFile.Load(plan.TargetPath, plan.TargetKey);
            MigrationJob scratch = new MigrationJob();
            List<JsonObject> rejected = new List<JsonObject>();
            for (int i = 0; i < source.Count; i++)
            {
                ApplyRecord(target, plan, scratch, source[i], rejected);
            }

            scratch.Counts.SourceRows = source.Count;
            return scratch.Counts;
        }

        /// <summary>Exports a job result as JSON and a human-readable summary.</summary>
        /// <param name="runId">The run id.</param>
        /// <param name="path">The export path.</param>
        /// <returns>The human-readable summary.</returns>
        public string Export(string runId, string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("The export path is required.", nameof(path));
            }

            MigrationJob job = this.Status(runId);
            string json = JsonSerializer.Serialize(job, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
            string summary = "Run " + job.RunId + ": " + job.Status
                + "; source=" + job.Counts.SourceRows.ToString(CultureInfo.InvariantCulture)
                + "; written=" + job.Counts.Written.ToString(CultureInfo.InvariantCulture)
                + "; skipped=" + job.Counts.Skipped.ToString(CultureInfo.InvariantCulture)
                + "; failed=" + job.Counts.Failed.ToString(CultureInfo.InvariantCulture)
                + "; unknown=" + job.Counts.Unknown.ToString(CultureInfo.InvariantCulture)
                + (job.Error == null ? string.Empty : "; error=" + job.Error);
            File.WriteAllText(path + ".summary.txt", summary + Environment.NewLine);
            return summary;
        }

        /// <summary>Finds a job by run id.</summary>
        /// <param name="runId">The run id.</param>
        /// <returns>The job, or null.</returns>
        public MigrationJob? FindJob(string runId)
        {
            return this.store.Load(runId);
        }

        /// <summary>Validates a plan and returns its digest.</summary>
        /// <param name="plan">The plan.</param>
        /// <returns>The digest.</returns>
        public static string Plan(AnointedAutomation.ETL.Recipes.MigrationPlan plan)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            plan.Validate();
            return plan.ComputeDigest();
        }

        /// <summary>Previews records without writing.</summary>
        /// <param name="plan">The plan.</param>
        /// <returns>The preview records.</returns>
        public static List<JsonObject> Preview(AnointedAutomation.ETL.Recipes.MigrationPlan plan)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            plan.Validate();
            List<JsonObject> source = ReadSource(plan);
            int count = Math.Min(plan.PreviewCount, source.Count);
            List<JsonObject> preview = new List<JsonObject>();
            for (int i = 0; i < count; i++)
            {
                preview.Add(source[i]);
            }

            return preview;
        }

        /// <summary>Reads all source records.</summary>
        /// <param name="plan">The plan.</param>
        /// <returns>The records.</returns>
        public static List<JsonObject> ReadSource(AnointedAutomation.ETL.Recipes.MigrationPlan plan)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            List<JsonObject> records = new List<JsonObject>();
            string text = File.ReadAllText(plan.SourcePath);
            if (string.Equals(plan.SourceFormat, "json", StringComparison.Ordinal))
            {
                JsonNode? node = JsonNode.Parse(text);
                JsonArray? array = node as JsonArray;
                if (array == null)
                {
                    throw new InvalidOperationException("The JSON source must be an array of objects.");
                }

                for (int i = 0; i < array.Count; i++)
                {
                    JsonObject? item = array[i] as JsonObject;
                    if (item == null)
                    {
                        throw new InvalidOperationException("The JSON source contains a non-object record at index " + i.ToString(CultureInfo.InvariantCulture) + ".");
                    }

                    records.Add(item);
                }

                return records;
            }

            string[] lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i]))
                {
                    continue;
                }

                JsonNode? node = JsonNode.Parse(lines[i]);
                JsonObject? item = node as JsonObject;
                if (item == null)
                {
                    throw new InvalidOperationException("The JSONL source contains a non-object record at line " + (i + 1).ToString(CultureInfo.InvariantCulture) + ".");
                }

                records.Add(item);
            }

            return records;
        }

        /// <summary>Reconciles unknown outcomes after verifying the target against the source.</summary>
        /// <param name="runId">The run id.</param>
        /// <param name="plan">The plan.</param>
        /// <returns>The reconciled job.</returns>
        public MigrationJob Reconcile(string runId, AnointedAutomation.ETL.Recipes.MigrationPlan plan)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            MigrationJob job = this.Status(runId);
            plan.Validate();
            if (!string.Equals(job.PlanDigest, plan.ComputeDigest(), StringComparison.Ordinal))
            {
                throw new InvalidOperationException(PlanDigestMismatchMessage);
            }

            if (job.Counts.Unknown == 0)
            {
                return job;
            }

            if (!Verify(plan))
            {
                throw new InvalidOperationException("Reconciliation failed: the target does not match the source.");
            }

            job.Counts.Unknown = 0;
            job.UpdatedAt = DateTimeOffset.UtcNow;
            this.store.Save(job);
            return job;
        }

        /// <summary>Requests cancellation of all in-process jobs.</summary>
        public void RequestStop()
        {
            foreach (KeyValuePair<string, CancellationTokenSource> pair in this.cancellationSources)
            {
                try
                {
                    pair.Value.Cancel();
                }
                catch (ObjectDisposedException ex)
                {
                    LogMessage.Warning("MigrationEngine: cancellation source was already disposed.", ex, (RunIdField, pair.Key));
                }
            }
        }

        /// <summary>Resumes a job from its checkpoint after explicit approval.</summary>
        /// <param name="runId">The run id.</param>
        /// <param name="plan">The plan.</param>
        /// <param name="approvedDigest">The approved plan digest.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The job.</returns>
        public async Task<MigrationJob> ResumeAsync(string runId, AnointedAutomation.ETL.Recipes.MigrationPlan plan, string approvedDigest, CancellationToken ct)
        {
            RunId.Validate(runId);
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            ValidateApplyRequest(plan, approvedDigest, plan.TargetPath, plan.Mode);
            MigrationJob? job = this.store.Load(runId);
            if (job == null)
            {
                throw new InvalidOperationException("Unknown run id: " + runId);
            }

            if (!string.Equals(job.PlanDigest, plan.ComputeDigest(), StringComparison.Ordinal))
            {
                throw new InvalidOperationException(PlanDigestMismatchMessage);
            }

            if (job.Counts.Unknown > 0)
            {
                throw new InvalidOperationException("The job has unknown outcomes; reconcile before resume.");
            }

            CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
            if (!this.cancellationSources.TryAdd(runId, linked))
            {
                linked.Dispose();
                throw new InvalidOperationException(RunAlreadyActivePrefix + runId);
            }

            bool gateAcquired = false;
            try
            {
                await this.gate.WaitAsync(GateWaitTimeout, linked.Token).ConfigureAwait(false);
                gateAcquired = true;
                job.Status = MigrationJobStatus.Running;
                job.Error = null;
                job.UpdatedAt = DateTimeOffset.UtcNow;
                this.store.Save(job);
                await this.RunAndMarkAsync(job, plan, job.LastProcessedIndex, linked.Token).ConfigureAwait(false);
                return job;
            }
            catch (TimeoutException ex)
            {
                LogMessage.Error("MigrationEngine: timed out waiting for another migration.", ex, (RunIdField, runId));
                throw new InvalidOperationException("Timed out waiting for another migration to finish.", ex);
            }
            finally
            {
                if (gateAcquired)
                {
                    this.gate.Release();
                }

                this.RemoveCancellation(runId);
            }
        }

        /// <summary>Stops background jobs and marks any remaining running job as terminal.</summary>
        /// <returns>A task that completes when shutdown is finished.</returns>
        public async Task ShutdownAsync()
        {
            this.RequestStop();
            DateTimeOffset deadline = DateTimeOffset.UtcNow.Add(ShutdownWaitTimeout);
            while (!this.backgroundTasks.IsEmpty && DateTimeOffset.UtcNow < deadline)
            {
                await Task.Delay(50).ConfigureAwait(false);
            }

            this.MarkRunningJobsTerminal(JobInterruptedByShutdownMessage);
        }

        /// <summary>Starts an approved apply as a background job and returns its current record.</summary>
        /// <param name="runId">The run id.</param>
        /// <param name="plan">The plan.</param>
        /// <param name="approvedDigest">The approved digest.</param>
        /// <param name="approvedTarget">The approved target.</param>
        /// <param name="approvedMode">The approved mode.</param>
        /// <returns>The running job record.</returns>
        public MigrationJob StartApply(string runId, AnointedAutomation.ETL.Recipes.MigrationPlan plan, string approvedDigest, string approvedTarget, string approvedMode)
        {
            RunId.Validate(runId);
            ValidateApplyRequest(plan, approvedDigest, approvedTarget, approvedMode);
            string digest = plan.ComputeDigest();
            MigrationJob? existing = this.store.Load(runId);
            if (existing != null && IsActive(existing.Status))
            {
                throw new InvalidOperationException(RunAlreadyActivePrefix + runId);
            }

            if (existing != null && !IsPending(existing.Status))
            {
                throw new InvalidOperationException("The run id already exists: " + runId);
            }

            if (existing != null && !string.Equals(existing.PlanDigest, digest, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(PlanDigestMismatchMessage);
            }

            CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();
            if (!this.cancellationSources.TryAdd(runId, cancellationTokenSource))
            {
                cancellationTokenSource.Dispose();
                throw new InvalidOperationException(RunAlreadyActivePrefix + runId);
            }

            MigrationJob job;
            try
            {
                this.PruneCompletedTasks();
                job = this.CreateRunningJob(runId, plan, existing);
            }
            catch (IOException ex)
            {
                LogMessage.Error(StartJobFailedMessage, ex, (RunIdField, runId));
                this.RemoveCancellation(runId);
                throw;
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Error(StartJobFailedMessage, ex, (RunIdField, runId));
                this.RemoveCancellation(runId);
                throw;
            }
            catch (InvalidOperationException ex)
            {
                LogMessage.Error(StartJobFailedMessage, ex, (RunIdField, runId));
                this.RemoveCancellation(runId);
                throw;
            }
            catch (ArgumentException ex)
            {
                LogMessage.Error(StartJobFailedMessage, ex, (RunIdField, runId));
                this.RemoveCancellation(runId);
                throw;
            }

            Task task = this.RunBackgroundAsync(job, plan, cancellationTokenSource);
            this.backgroundTasks[runId] = task;
            return job;
        }

        /// <summary>Gets a job status.</summary>
        /// <param name="runId">The run id.</param>
        /// <returns>The job.</returns>
        public MigrationJob Status(string runId)
        {
            MigrationJob? job = this.store.Load(runId);
            if (job == null)
            {
                throw new InvalidOperationException("Unknown run id: " + runId);
            }

            return job;
        }

        /// <summary>Saves a job to the store.</summary>
        /// <param name="job">The job.</param>
        public void StoreJob(MigrationJob job)
        {
            if (job == null)
            {
                throw new ArgumentNullException(nameof(job));
            }

            this.store.Save(job);
        }

        /// <summary>Verifies the target against the source by target key and value.</summary>
        /// <param name="plan">The plan.</param>
        /// <returns>True when every source record is present in the target with the same value.</returns>
        public static bool Verify(AnointedAutomation.ETL.Recipes.MigrationPlan plan)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            plan.Validate();
            List<JsonObject> source = ReadSource(plan);
            TargetFile target = TargetFile.Load(plan.TargetPath, plan.TargetKey);
            for (int i = 0; i < source.Count; i++)
            {
                JsonObject record = source[i];
                if (!record.ContainsKey(plan.TargetKey))
                {
                    return false;
                }

                JsonNode? keyNode = record[plan.TargetKey];
                if (keyNode == null)
                {
                    return false;
                }

                string key = keyNode.ToString();
                JsonObject? saved;
                if (!target.TryGet(key, out saved) || saved == null)
                {
                    return false;
                }

                if (!JsonNode.DeepEquals(record, saved))
                {
                    return false;
                }
            }

            return true;
        }

        internal static void ApplyRecord(TargetFile target, AnointedAutomation.ETL.Recipes.MigrationPlan plan, MigrationJob job, JsonObject record, List<JsonObject> rejected)
        {
            ApplyOutcome outcome = target.Apply(plan.Mode, record);
            if (outcome == ApplyOutcome.Written)
            {
                job.Counts.Written++;
                return;
            }

            if (outcome == ApplyOutcome.Skipped)
            {
                job.Counts.Skipped++;
                return;
            }

            job.Counts.Failed++;
            rejected.Add(record);
        }

        internal static bool IsActive(MigrationJobStatus status)
        {
            return status == MigrationJobStatus.Running;
        }

        internal static bool IsPending(MigrationJobStatus status)
        {
            return status == MigrationJobStatus.Pending;
        }

        internal static void ValidateApplyRequest(AnointedAutomation.ETL.Recipes.MigrationPlan plan, string approvedDigest, string approvedTarget, string approvedMode)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            plan.Validate();
            string digest = plan.ComputeDigest();
            if (!string.Equals(digest, approvedDigest, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("The plan digest does not match the approved digest.");
            }

            if (!string.Equals(Path.GetFullPath(plan.TargetPath), Path.GetFullPath(approvedTarget), StringComparison.Ordinal))
            {
                throw new InvalidOperationException("The target path does not match the approved target.");
            }

            if (!string.Equals(plan.Mode, approvedMode, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("The mode does not match the approved mode.");
            }
        }

        private void ClearCancelQuietly(string runId)
        {
            try
            {
                this.store.ClearCancel(runId);
            }
            catch (IOException ex)
            {
                LogMessage.Warning("MigrationEngine: could not clear the cancel request.", ex, (RunIdField, runId));
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Warning("MigrationEngine: could not clear the cancel request.", ex, (RunIdField, runId));
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning("MigrationEngine: could not clear the cancel request.", ex, (RunIdField, runId));
            }
        }

        private MigrationJob CreateRunningJob(string runId, AnointedAutomation.ETL.Recipes.MigrationPlan plan, MigrationJob? existing)
        {
            MigrationJob job;
            if (existing == null)
            {
                job = new MigrationJob();
            }
            else
            {
                job = existing;
            }

            job.RunId = runId;
            job.PlanDigest = plan.ComputeDigest();
            job.PlanPath = plan.SourcePath;
            job.Status = MigrationJobStatus.Running;
            job.Error = null;
            job.LastProcessedIndex = 0;
            job.Counts = new MigrationCounts();
            job.SourceChecksum = ComputeChecksum(plan.SourcePath);
            job.TargetChecksum = string.Empty;
            job.UpdatedAt = DateTimeOffset.UtcNow;
            this.store.Save(job);
            return job;
        }

        private void MarkRunningJobsTerminal(string error)
        {
            string[] ids = this.store.List();
            for (int i = 0; i < ids.Length; i++)
            {
                try
                {
                    MigrationJob? job = this.store.Load(ids[i]);
                    if (job != null && IsActive(job.Status))
                    {
                        job.Status = MigrationJobStatus.Failed;
                        job.Error = error;
                        job.UpdatedAt = DateTimeOffset.UtcNow;
                        this.store.Save(job);
                    }
                }
                catch (IOException ex)
                {
                    LogMessage.Warning(MarkJobTerminalFailedMessage, ex, (RunIdField, ids[i]));
                }
                catch (UnauthorizedAccessException ex)
                {
                    LogMessage.Warning(MarkJobTerminalFailedMessage, ex, (RunIdField, ids[i]));
                }
                catch (JsonException ex)
                {
                    LogMessage.Warning(MarkJobTerminalFailedMessage, ex, (RunIdField, ids[i]));
                }
                catch (ArgumentException ex)
                {
                    LogMessage.Warning(MarkJobTerminalFailedMessage, ex, (RunIdField, ids[i]));
                }
            }
        }

        private void MarkTerminal(MigrationJob job, MigrationJobStatus status, string? error)
        {
            job.Status = status;
            job.Error = error;
            job.UpdatedAt = DateTimeOffset.UtcNow;
            this.store.Save(job);
        }

        private void PruneCompletedTasks()
        {
            foreach (KeyValuePair<string, Task> pair in this.backgroundTasks)
            {
                if (pair.Value.IsCompleted)
                {
                    this.backgroundTasks.TryRemove(pair.Key, out _);
                }
            }
        }

        private void RecoverStaleJobs()
        {
            string[] ids = this.store.List();
            for (int i = 0; i < ids.Length; i++)
            {
                try
                {
                    MigrationJob? job = this.store.Load(ids[i]);
                    if (job != null && IsActive(job.Status))
                    {
                        job.Status = MigrationJobStatus.Failed;
                        job.Error = JobInterruptedByRestartMessage;
                        job.UpdatedAt = DateTimeOffset.UtcNow;
                        this.store.Save(job);
                        LogMessage.Warning("MigrationEngine: recovered a running job left by a previous process.", null, (RunIdField, ids[i]));
                    }
                }
                catch (IOException ex)
                {
                    LogMessage.Warning(RecoverStaleJobFailedMessage, ex, (RunIdField, ids[i]));
                }
                catch (UnauthorizedAccessException ex)
                {
                    LogMessage.Warning(RecoverStaleJobFailedMessage, ex, (RunIdField, ids[i]));
                }
                catch (JsonException ex)
                {
                    LogMessage.Warning(RecoverStaleJobFailedMessage, ex, (RunIdField, ids[i]));
                }
                catch (ArgumentException ex)
                {
                    LogMessage.Warning(RecoverStaleJobFailedMessage, ex, (RunIdField, ids[i]));
                }
            }
        }

        private void RemoveCancellation(string runId)
        {
            if (this.cancellationSources.TryRemove(runId, out CancellationTokenSource? cancellationTokenSource))
            {
                cancellationTokenSource.Dispose();
            }
        }

        private async Task RunAndMarkAsync(MigrationJob job, AnointedAutomation.ETL.Recipes.MigrationPlan plan, int startIndex, CancellationToken ct)
        {
            try
            {
                await this.RunJobAsync(job, plan, startIndex, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException ex)
            {
                LogMessage.Warning("MigrationEngine: the job was cancelled.", ex, (RunIdField, job.RunId));
                this.MarkTerminal(job, MigrationJobStatus.Cancelled, null);
                throw;
            }
            catch (Exception ex)
            {
                LogMessage.Error("MigrationEngine: the job failed.", ex, (RunIdField, job.RunId));
                this.MarkTerminal(job, MigrationJobStatus.Failed, MigrationFailedMessage);
                throw;
            }
        }

        private async Task RunBackgroundAsync(MigrationJob job, AnointedAutomation.ETL.Recipes.MigrationPlan plan, CancellationTokenSource cancellationTokenSource)
        {
            bool gateAcquired = false;
            bool slotAcquired = false;
            try
            {
                await this.slots.WaitAsync(cancellationTokenSource.Token).ConfigureAwait(false);
                slotAcquired = true;
                await this.gate.WaitAsync(cancellationTokenSource.Token).ConfigureAwait(false);
                gateAcquired = true;
                await this.RunJobAsync(job, plan, job.LastProcessedIndex, cancellationTokenSource.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException ex)
            {
                LogMessage.Warning("MigrationEngine: background job cancelled.", ex, (RunIdField, job.RunId));
                this.MarkTerminal(job, MigrationJobStatus.Cancelled, null);
            }
            catch (InvalidOperationException ex)
            {
                LogMessage.Error(BackgroundJobFailedMessage, ex, (RunIdField, job.RunId));
                this.MarkTerminal(job, MigrationJobStatus.Failed, MigrationFailedMessage);
            }
            catch (ArgumentException ex)
            {
                LogMessage.Error(BackgroundJobFailedMessage, ex, (RunIdField, job.RunId));
                this.MarkTerminal(job, MigrationJobStatus.Failed, MigrationFailedMessage);
            }
            catch (JsonException ex)
            {
                LogMessage.Error(BackgroundJobFailedMessage, ex, (RunIdField, job.RunId));
                this.MarkTerminal(job, MigrationJobStatus.Failed, MigrationFailedMessage);
            }
            catch (FormatException ex)
            {
                LogMessage.Error(BackgroundJobFailedMessage, ex, (RunIdField, job.RunId));
                this.MarkTerminal(job, MigrationJobStatus.Failed, MigrationFailedMessage);
            }
            catch (IOException ex)
            {
                LogMessage.Error(BackgroundJobFailedMessage, ex, (RunIdField, job.RunId));
                this.MarkTerminal(job, MigrationJobStatus.Failed, MigrationFailedMessage);
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Error(BackgroundJobFailedMessage, ex, (RunIdField, job.RunId));
                this.MarkTerminal(job, MigrationJobStatus.Failed, MigrationFailedMessage);
            }
            finally
            {
                if (gateAcquired)
                {
                    this.gate.Release();
                }

                if (slotAcquired)
                {
                    this.slots.Release();
                }

                this.ClearCancelQuietly(job.RunId);
                this.RemoveCancellation(job.RunId);
                this.backgroundTasks.TryRemove(job.RunId, out _);
            }
        }

        private async Task RunJobAsync(MigrationJob job, AnointedAutomation.ETL.Recipes.MigrationPlan plan, int startIndex, CancellationToken ct)
        {
            List<JsonObject> source = ReadSource(plan);
            TargetFile target = TargetFile.Load(plan.TargetPath, plan.TargetKey);
            int batchSize = plan.BatchSize;
            int index = startIndex;

            while (index < source.Count)
            {
                ct.ThrowIfCancellationRequested();
                if (this.store.IsCancelRequested(job.RunId))
                {
                    throw new OperationCanceledException("Cancellation was requested for the run.", ct);
                }

                int batchStart = index;
                int end = Math.Min(index + batchSize, source.Count);
                List<JsonObject> rejected = new List<JsonObject>();
                for (int i = index; i < end; i++)
                {
                    ApplyRecord(target, plan, job, source[i], rejected);
                }

                index = end;
                job.LastProcessedIndex = index;
                job.Counts.SourceRows = source.Count;
                job.UpdatedAt = DateTimeOffset.UtcNow;
                target.Save(plan.TargetPath);
                if (!string.IsNullOrWhiteSpace(plan.RejectedRowsPath))
                {
                    WriteRejectedRows(plan.RejectedRowsPath, rejected);
                }

                try
                {
                    this.store.Save(job);
                }
                catch (IOException ex)
                {
                    job.Counts.Unknown += end - batchStart;
                    LogMessage.Error("MigrationEngine: checkpoint save failed; row outcomes are unknown.", ex, (RunIdField, job.RunId));
                    throw;
                }
                catch (UnauthorizedAccessException ex)
                {
                    job.Counts.Unknown += end - batchStart;
                    LogMessage.Error("MigrationEngine: checkpoint save failed; row outcomes are unknown.", ex, (RunIdField, job.RunId));
                    throw;
                }

                await Task.Yield();
            }

            job.Status = MigrationJobStatus.Completed;
            job.TargetChecksum = ComputeChecksum(plan.TargetPath);
            job.UpdatedAt = DateTimeOffset.UtcNow;
            this.store.Save(job);
        }

        private static void WriteRejectedRows(string path, List<JsonObject> rejected)
        {
            if (rejected.Count == 0)
            {
                return;
            }

            string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            List<string> lines = new List<string>();
            for (int i = 0; i < rejected.Count; i++)
            {
                lines.Add(rejected[i].ToJsonString());
            }

            File.AppendAllLines(path, lines, new UTF8Encoding(false));
        }
    }
}
