// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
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
    /// <summary>
    /// The local migration engine shared by the CLI and the graphical client host. It reads a file
    /// source, validates records, and writes to a file-backed target database with idempotent keys.
    /// </summary>
    public sealed class MigrationEngine
    {
        private const string BackgroundJobFailedMessage = "MigrationEngine: background job failed.";
        private const string MigrationFailedMessage = "The migration failed.";
        private const string RunIdField = "runId";

        private readonly ConcurrentDictionary<string, CancellationTokenSource> cancellationSources = new ConcurrentDictionary<string, CancellationTokenSource>();
        private readonly SemaphoreSlim gate = new SemaphoreSlim(1, 1);
        private readonly IJobStore store;

        /// <summary>Creates an engine.</summary>
        /// <param name="store">The job store.</param>
        public MigrationEngine(IJobStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
        }

        /// <summary>Applies a plan after explicit approval.</summary>
        /// <param name="plan">The plan.</param>
        /// <param name="approvedDigest">The approved plan digest.</param>
        /// <param name="approvedTarget">The approved target path.</param>
        /// <param name="approvedMode">The approved mode.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The job.</returns>
        public async Task<MigrationJob> ApplyAsync(MigrationPlan plan, string approvedDigest, string approvedTarget, string approvedMode, CancellationToken ct)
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
        public async Task<MigrationJob> ApplyWithRunIdAsync(string runId, MigrationPlan plan, string approvedDigest, string approvedTarget, string approvedMode, CancellationToken ct)
        {
            ValidateApplyRequest(plan, approvedDigest, approvedTarget, approvedMode);
            CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();
            this.cancellationSources[runId] = cancellationTokenSource;

            await this.gate.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                MigrationJob job = this.CreateRunningJob(runId, plan);
                try
                {
                    await this.RunJobAsync(job, plan, job.LastProcessedIndex, cancellationTokenSource.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    this.MarkTerminal(job, MigrationJobStatus.Cancelled, null);
                    throw;
                }
                catch (Exception ex) when (IsHandled(ex))
                {
                    this.MarkTerminal(job, MigrationJobStatus.Failed, MigrationFailedMessage);
                    LogMessage.Error("MigrationEngine: the job failed.", ex, ("runId", job.RunId));
                    throw;
                }

                return job;
            }
            finally
            {
                this.gate.Release();
                this.RemoveCancellation(runId);
            }
        }

        /// <summary>Cancels a running job.</summary>
        /// <param name="runId">The run id.</param>
        public void Cancel(string runId)
        {
            MigrationJob? job = this.store.Load(runId);
            if (job == null)
            {
                throw new InvalidOperationException("Unknown run id: " + runId);
            }

            if (this.cancellationSources.TryGetValue(runId, out CancellationTokenSource? cancellationTokenSource))
            {
                cancellationTokenSource.Cancel();
            }

            if (job.Status == MigrationJobStatus.Running)
            {
                job.Status = MigrationJobStatus.Cancelled;
                job.UpdatedAt = DateTimeOffset.UtcNow;
            }

            this.store.Save(job);
            this.cancellationSources.TryRemove(runId, out _);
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
                    builder.Append(hash[i].ToString("x2"));
                }

                return builder.ToString();
            }
        }

        /// <summary>Runs a dry-run with zero target writes.</summary>
        /// <param name="plan">The plan.</param>
        /// <returns>The counts.</returns>
        public static MigrationCounts DryRun(MigrationPlan plan)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            plan.Validate();
            List<JsonObject> source = ReadSource(plan);
            MigrationCounts counts = new MigrationCounts { SourceRows = source.Count };
            for (int i = 0; i < source.Count; i++)
            {
                if (source[i].ContainsKey(plan.TargetKey))
                {
                    counts.Written++;
                }
                else
                {
                    counts.Failed++;
                }
            }

            return counts;
        }

        /// <summary>Exports a job result as JSON.</summary>
        /// <param name="runId">The run id.</param>
        /// <param name="path">The export path.</param>
        public void Export(string runId, string path)
        {
            MigrationJob job = this.Status(runId);
            string json = JsonSerializer.Serialize(job, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
        }

        /// <summary>Validates a plan and returns its digest.</summary>
        /// <param name="plan">The plan.</param>
        /// <returns>The digest.</returns>
        public static string Plan(MigrationPlan plan)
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
        public static List<JsonObject> Preview(MigrationPlan plan)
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
        public static List<JsonObject> ReadSource(MigrationPlan plan)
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
                        throw new InvalidOperationException("The JSON source contains a non-object record at index " + i.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".");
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
                    throw new InvalidOperationException("The JSONL source contains a non-object record at line " + (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + ".");
                }

                records.Add(item);
            }

            return records;
        }

        /// <summary>Resumes a job from its checkpoint.</summary>
        /// <param name="runId">The run id.</param>
        /// <param name="plan">The plan.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The job.</returns>
        public async Task<MigrationJob> ResumeAsync(string runId, MigrationPlan plan, CancellationToken ct)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            MigrationJob? job = this.store.Load(runId);
            if (job == null)
            {
                throw new InvalidOperationException("Unknown run id: " + runId);
            }

            plan.Validate();
            if (!string.Equals(job.PlanDigest, plan.ComputeDigest(), StringComparison.Ordinal))
            {
                throw new InvalidOperationException("The plan digest does not match the job.");
            }

            if (job.Counts.Unknown > 0)
            {
                throw new InvalidOperationException("The job has unknown outcomes; reconcile before resume.");
            }

            CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();
            this.cancellationSources[runId] = cancellationTokenSource;
            await this.gate.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                job.Status = MigrationJobStatus.Running;
                job.Error = null;
                job.UpdatedAt = DateTimeOffset.UtcNow;
                this.store.Save(job);
                await this.RunJobAsync(job, plan, job.LastProcessedIndex, cancellationTokenSource.Token).ConfigureAwait(false);
                return job;
            }
            catch (OperationCanceledException)
            {
                this.MarkTerminal(job, MigrationJobStatus.Cancelled, null);
                throw;
            }
            catch (Exception ex) when (IsHandled(ex))
            {
                LogMessage.Error("MigrationEngine: resume failed.", ex, (RunIdField, job.RunId));
                this.MarkTerminal(job, MigrationJobStatus.Failed, MigrationFailedMessage);
                throw;
            }
            finally
            {
                this.gate.Release();
                this.RemoveCancellation(runId);
            }
        }

        /// <summary>Starts an approved apply as a background job and returns its current record.</summary>
        /// <param name="runId">The run id.</param>
        /// <param name="plan">The plan.</param>
        /// <param name="approvedDigest">The approved digest.</param>
        /// <param name="approvedTarget">The approved target.</param>
        /// <param name="approvedMode">The approved mode.</param>
        /// <returns>The running job record.</returns>
        public MigrationJob StartApply(string runId, MigrationPlan plan, string approvedDigest, string approvedTarget, string approvedMode)
        {
            RunId.Validate(runId);
            ValidateApplyRequest(plan, approvedDigest, approvedTarget, approvedMode);
            MigrationJob? existing = this.store.Load(runId);
            if (existing != null && IsActive(existing.Status))
            {
                throw new InvalidOperationException("The run is already active: " + runId);
            }

            CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();
            if (!this.cancellationSources.TryAdd(runId, cancellationTokenSource))
            {
                cancellationTokenSource.Dispose();
                throw new InvalidOperationException("The run is already active: " + runId);
            }

            MigrationJob job;
            try
            {
                job = this.CreateRunningJob(runId, plan);
            }
            catch (Exception ex)
            {
                LogMessage.Error("MigrationEngine: creating the running job failed.", ex, ("runId", runId));
                this.RemoveCancellation(runId);
                throw;
            }

            _ = Task.Run(async () => await this.RunBackgroundAsync(job, plan, cancellationTokenSource).ConfigureAwait(false));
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

        /// <summary>Verifies the target against the source.</summary>
        /// <param name="plan">The plan.</param>
        /// <returns>True when counts and checksums match.</returns>
        public static bool Verify(MigrationPlan plan)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            plan.Validate();
            List<JsonObject> source = ReadSource(plan);
            List<JsonObject> target = ReadSource(new MigrationPlan
            {
                SourcePath = plan.TargetPath,
                SourceFormat = plan.TargetFormat,
                TargetPath = plan.SourcePath,
                TargetFormat = plan.SourceFormat,
                Mode = plan.Mode,
                BatchSize = plan.BatchSize,
                PreviewCount = plan.PreviewCount,
                TargetKey = plan.TargetKey,
            });

            if (source.Count != target.Count)
            {
                return false;
            }

            return string.Equals(ComputeChecksum(plan.SourcePath), ComputeChecksum(plan.TargetPath), StringComparison.Ordinal);
        }

        internal static void ApplyRecord(Dictionary<string, JsonObject> target, MigrationPlan plan, MigrationJob job, JsonObject record)
        {
            if (!record.ContainsKey(plan.TargetKey))
            {
                job.Counts.Failed++;
                return;
            }

            JsonNode? keyNode = record[plan.TargetKey];
            if (keyNode == null)
            {
                throw new InvalidOperationException("The target key is missing.");
            }

            string key = keyNode.ToString();
            if (target.ContainsKey(key))
            {
                if (string.Equals(plan.Mode, "upsert", StringComparison.Ordinal))
                {
                    target[key] = record;
                    job.Counts.Written++;
                    return;
                }

                job.Counts.Skipped++;
                return;
            }

            target[key] = record;
            job.Counts.Written++;
        }

        internal static bool IsActive(MigrationJobStatus status)
        {
            return status == MigrationJobStatus.Running;
        }

        internal static bool IsHandled(Exception ex)
        {
            return ex is InvalidOperationException
                || ex is ArgumentException
                || ex is JsonException
                || ex is IOException
                || ex is UnauthorizedAccessException
                || ex is FormatException;
        }

        internal static Dictionary<string, JsonObject> LoadTarget(string path, string keyField)
        {
            Dictionary<string, JsonObject> target = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
            bool hasFile = File.Exists(path);

            if (hasFile)
            {
                string[] lines = File.ReadAllLines(path);
                for (int i = 0; i < lines.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(lines[i]))
                    {
                        continue;
                    }

                    JsonNode? node = JsonNode.Parse(lines[i]);
                    if (node == null)
                    {
                        continue;
                    }

                    JsonObject? item = node as JsonObject;
                    if (item == null)
                    {
                        continue;
                    }

                    JsonNode? keyNode = item[keyField];
                    if (keyNode != null)
                    {
                        string key = keyNode.ToString();
                        target[key] = item;
                    }
                }
            }

            return target;
        }

        internal static void SaveTarget(string path, Dictionary<string, JsonObject> target)
        {
            string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string temp = path + ".tmp";
            List<string> preservedLines = new List<string>();

            if (File.Exists(path))
            {
                string[] existingLines = File.ReadAllLines(path);
                
                for (int i = 0; i < existingLines.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(existingLines[i]))
                    {
                        continue;
                    }

                    JsonNode? node = JsonNode.Parse(existingLines[i]);
                    JsonObject? item = node as JsonObject;
                    
                    if (item != null && item.ContainsKey(keyField))
                    {
                        string key = item[keyField].ToString();
                        if (target.ContainsKey(key))
                        {
                            preservedLines.Add(target[key].ToJsonString());
                        }
                        else
                        {
                            preservedLines.Add(existingLines[i]);
                        }
                    }
                    else
                    {
                        preservedLines.Add(existingLines[i]);
                    }
                }
            }

            using (StreamWriter writer = new StreamWriter(temp, false, new UTF8Encoding(false)))
            {
                foreach (string line in preservedLines)
                {
                    writer.WriteLine(line);
                }
                
                foreach (var pair in target)
                {
                    bool alreadyExists = preservedLines.Any(l =>
                    {
                        try
                        {
                            JsonNode n = JsonNode.Parse(l);
                            return n is JsonObject obj && obj.ContainsKey(keyField) && obj[keyField].ToString() == pair.Key;
                        }
                        catch { return false; }
                    });
                    
                    if (!alreadyExists)
                    {
                        writer.WriteLine(pair.Value.ToJsonString());
                    }
                }
            }

            File.Move(temp, path, true);
        }            File.Move(temp, path, true);
        }
        internal static void ValidateApplyRequest(MigrationPlan plan, string approvedDigest, string approvedTarget, string approvedMode)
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

        internal static void ValidateRunId(string runId)
        {
            RunId.Validate(runId);
        }
        private MigrationJob CreateRunningJob(string runId, MigrationPlan plan)
        {
            MigrationJob? loadedJob = this.store.Load(runId);
            MigrationJob job = loadedJob == null ? new MigrationJob() : loadedJob;
            job.RunId = runId;
            job.PlanDigest = plan.ComputeDigest();
            job.PlanPath = plan.SourcePath;
            job.Status = MigrationJobStatus.Running;
            job.Error = null;
            job.SourceChecksum = ComputeChecksum(plan.SourcePath);
            job.UpdatedAt = DateTimeOffset.UtcNow;
            this.store.Save(job);
            return job;
        }

        private void MarkTerminal(MigrationJob job, MigrationJobStatus status, string? error)
        {
            job.Status = status;
            job.Error = error;
            job.UpdatedAt = DateTimeOffset.UtcNow;
            this.store.Save(job);
        }

        private void RemoveCancellation(string runId)
        {
            if (this.cancellationSources.TryRemove(runId, out CancellationTokenSource? cancellationTokenSource))
            {
                cancellationTokenSource.Dispose();
            }
        }

        private async Task RunBackgroundAsync(MigrationJob job, MigrationPlan plan, CancellationTokenSource cancellationTokenSource)
        {
            bool gateAcquired = false;
            try
            {
                await this.gate.WaitAsync(cancellationTokenSource.Token).ConfigureAwait(false);
                gateAcquired = true;
                await this.RunJobAsync(job, plan, job.LastProcessedIndex, cancellationTokenSource.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException ex)
            {
                LogMessage.Warning("MigrationEngine: background job cancelled.", ex, (RunIdField, job.RunId));
                this.MarkTerminal(job, MigrationJobStatus.Cancelled, null);
            }
            catch (ArgumentException ex)
            {
                LogMessage.Error(BackgroundJobFailedMessage, ex, (RunIdField, job.RunId));
                this.MarkTerminal(job, MigrationJobStatus.Failed, MigrationFailedMessage);
            }
            catch (FormatException ex)
            {
                LogMessage.Error(BackgroundJobFailedMessage, ex, (RunIdField, job.RunId));
                this.MarkTerminal(job, MigrationJobStatus.Failed, MigrationFailedMessage);
            }
            catch (InvalidOperationException ex)
            {
                LogMessage.Error(BackgroundJobFailedMessage, ex, (RunIdField, job.RunId));
                this.MarkTerminal(job, MigrationJobStatus.Failed, MigrationFailedMessage);
            }
            catch (IOException ex)
            {
                LogMessage.Error(BackgroundJobFailedMessage, ex, (RunIdField, job.RunId));
                this.MarkTerminal(job, MigrationJobStatus.Failed, MigrationFailedMessage);
            }
            catch (JsonException ex)
            {
                LogMessage.Error(BackgroundJobFailedMessage, ex, (RunIdField, job.RunId));
                this.MarkTerminal(job, MigrationJobStatus.Failed, MigrationFailedMessage);
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Error(BackgroundJobFailedMessage, ex, (RunIdField, job.RunId));
                this.MarkTerminal(job, MigrationJobStatus.Failed, MigrationFailedMessage);
            }
            catch (Exception ex)
            {
                LogMessage.Error(BackgroundJobFailedMessage, ex, (RunIdField, job.RunId));
                this.MarkTerminal(job, MigrationJobStatus.Failed, MigrationFailedMessage);
                throw;
            }
            finally
            {
                if (gateAcquired)
                {
                    this.gate.Release();
                }

                this.RemoveCancellation(job.RunId);
            }
        }

        private async Task RunJobAsync(MigrationJob job, MigrationPlan plan, int startIndex, CancellationToken ct)
        {
            List<JsonObject> source = ReadSource(plan);
            Dictionary<string, JsonObject> target = LoadTarget(plan.TargetPath, plan.TargetKey);
            int batchSize = plan.BatchSize;
            int index = startIndex;

            while (index < source.Count)
            {
                ct.ThrowIfCancellationRequested();
                int end = Math.Min(index + batchSize, source.Count);
                for (int i = index; i < end; i++)
                {
                    ApplyRecord(target, plan, job, source[i]);
                }

                index = end;
                job.LastProcessedIndex = index;
                job.Counts.SourceRows = source.Count;
                job.UpdatedAt = DateTimeOffset.UtcNow;
                SaveTarget(plan.TargetPath, target);
                this.store.Save(job);
                await Task.Yield();
            }

            ct.ThrowIfCancellationRequested();
            SaveTarget(plan.TargetPath, target);
            job.Status = MigrationJobStatus.Completed;
            job.TargetChecksum = ComputeChecksum(plan.TargetPath);
            job.UpdatedAt = DateTimeOffset.UtcNow;
            this.store.Save(job);
        }


    }
}
