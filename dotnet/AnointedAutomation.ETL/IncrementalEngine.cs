// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.DataMapper;

namespace AnointedAutomation.ETL
{
    /// <summary>Progress for an incremental or backfill run.</summary>
    public sealed class IncrementalProgress
    {
        /// <summary>Gets or sets records processed so far.</summary>
        public int RecordsProcessed { get; set; }

        /// <summary>Gets or sets the zero-based window index being processed.</summary>
        public int WindowIndex { get; set; }
    }

    /// <summary>
    /// Runs provider-neutral incremental extraction with overlap windows, version dedupe,
    /// target read-back verification, gated high-water marks and approved backfills.
    /// It never deletes and never claims complete change data capture from polling.
    /// </summary>
    public sealed class IncrementalEngine
    {
        private const string MaxTieBreaker = "\uFFFF";

        private readonly ICheckpointStore checkpointStore;

        /// <summary>Creates an engine.</summary>
        /// <param name="checkpointStore">Checkpoint store used for watermarks and applied versions.</param>
        public IncrementalEngine(ICheckpointStore checkpointStore)
        {
            if (checkpointStore == null)
            {
                throw new ArgumentNullException(nameof(checkpointStore));
            }

            this.checkpointStore = checkpointStore;
        }

        /// <summary>Runs one window from the persisted watermark (or the supplied start cursor) to the source's consistent upper bound.</summary>
        /// <param name="plan">Incremental plan.</param>
        /// <param name="source">Incremental source adapter.</param>
        /// <param name="target">Target adapter.</param>
        /// <param name="options">Run options.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <param name="progress">Optional progress reporter.</param>
        /// <returns>The incremental run summary.</returns>
        public async Task<IncrementalRunSummary> RunIncrementalAsync(
            IncrementalPlan plan,
            IIncrementalSourceAdapter source,
            ITargetAdapter target,
            IncrementalRunOptions options,
            CancellationToken cancellationToken,
            IProgress<IncrementalProgress>? progress = null)
        {
            ValidateRunArguments(plan, source, target, options);
            string planHash = plan.ComputePlanHash();
            string sourceFingerprint = await source.GetFingerprintAsync(cancellationToken).ConfigureAwait(false);
            AssertFingerprint(options, sourceFingerprint, planHash);

            IncrementalCheckpoint? checkpoint = null;
            if (options.AllowResume)
            {
                checkpoint = await checkpointStore.LoadIncrementalAsync(planHash, sourceFingerprint, cancellationToken).ConfigureAwait(false);
            }

            IncrementalCursor? start = null;
            if (checkpoint != null)
            {
                start = checkpoint.Watermark;
            }
            else
            {
                start = options.StartCursor;
            }

            if (start == null)
            {
                throw new InvalidOperationException("No incremental checkpoint exists and no StartCursor was supplied. Provide an approved starting cursor or enable resume.");
            }

            IReadOnlyDictionary<string, string>? appliedVersions = null;
            if (checkpoint != null)
            {
                appliedVersions = checkpoint.AppliedVersions;
            }

            Dictionary<string, IncrementalCursor> versions = LoadVersions(appliedVersions);
            IncrementalCursor upper = await source.GetUpperBoundAsync(cancellationToken).ConfigureAwait(false);
            IncrementalCursor lower = ComputeLowerBound(start, plan.Settings);
            EnsureWithinRetention(lower, plan.Settings);

            if (upper.CompareTo(lower) <= 0)
            {
                return BuildEmptySummary(plan, planHash, sourceFingerprint, start, checkpoint != null, options.DryRun);
            }

            IncrementalWindow window = new IncrementalWindow(lower, upper);
            WindowProcessingResult result = await ProcessWindowAsync(
                new WindowContext(plan, source, target, DataMap.Create(plan.Migration.Mappings), options.DryRun),
                window,
                versions,
                options.DryRun,
                0,
                cancellationToken,
                progress).ConfigureAwait(false);

            IncrementalRunContext context = new IncrementalRunContext
            {
                Plan = plan,
                PlanHash = planHash,
                SourceFingerprint = sourceFingerprint,
                Start = start,
                Versions = versions,
                Options = options,
                Window = window,
                Result = result,
                Resumed = checkpoint != null
            };

            IncrementalCompletion completion = await FinalizeIncrementalRunAsync(context, cancellationToken).ConfigureAwait(false);
            IncrementalWindowResult windowResult = new IncrementalWindowResult(
                window.LowerBoundExclusive,
                window.UpperBoundInclusive,
                result.RecordsRead,
                result.Written,
                result.Skipped,
                result.Quarantined,
                result.Failed,
                result.Unresolved,
                result.Tombstones,
                options.DryRun || result.Verified,
                completion.Advanced);

            IncrementalRunSummarySpec spec = new IncrementalRunSummarySpec
            {
                PlanName = plan.Migration.Name,
                PlanHash = planHash,
                SourceFingerprint = sourceFingerprint,
                WatermarkBefore = start,
                WatermarkAfter = completion.WatermarkAfter,
                Resumed = context.Resumed,
                DryRun = options.DryRun,
                Completed = completion.Completed,
                VerificationSucceeded = options.DryRun || result.Verified,
                CheckpointSaved = completion.CheckpointSaved,
                RecordsRead = result.RecordsRead,
                Written = result.Written,
                Skipped = result.Skipped,
                Quarantined = result.Quarantined,
                Failed = result.Failed,
                Unresolved = result.Unresolved,
                Tombstones = result.Tombstones,
                Rows = result.Rows,
                TombstoneRows = result.TombstoneRows,
                Windows = new List<IncrementalWindowResult> { windowResult },
                BlockingReason = completion.BlockingReason
            };

            return new IncrementalRunSummary(spec);
        }

        /// <summary>Builds a summary for a window with no records to read.</summary>
        private static IncrementalRunSummary BuildEmptySummary(
            IncrementalPlan plan,
            string planHash,
            string sourceFingerprint,
            IncrementalCursor watermark,
            bool resumed,
            bool dryRun)
        {
            IncrementalRunSummarySpec spec = new IncrementalRunSummarySpec
            {
                PlanName = plan.Migration.Name,
                PlanHash = planHash,
                SourceFingerprint = sourceFingerprint,
                WatermarkBefore = watermark,
                WatermarkAfter = watermark,
                Resumed = resumed,
                DryRun = dryRun,
                Completed = !dryRun,
                VerificationSucceeded = true,
                CheckpointSaved = false,
                RecordsRead = 0,
                Rows = new List<RowResult>(),
                TombstoneRows = new List<RowResult>(),
                Windows = new List<IncrementalWindowResult>(),
                BlockingReason = null
            };

            return new IncrementalRunSummary(spec);
        }

        /// <summary>Finalizes an incremental run, advancing the watermark only after verification.</summary>
        private async Task<IncrementalCompletion> FinalizeIncrementalRunAsync(IncrementalRunContext context, CancellationToken cancellationToken)
        {
            if (context.Options.DryRun)
            {
                return new IncrementalCompletion(context.Start, false, false, context.Result.BlockingReason, false);
            }

            if (!context.Result.Verified)
            {
                return new IncrementalCompletion(context.Start, false, false, "Target read-back verification failed; the watermark was not advanced and no checkpoint was saved.", false);
            }

            if (context.Result.Blocking)
            {
                IncrementalCheckpoint blocked = new IncrementalCheckpoint(context.PlanHash, context.SourceFingerprint, context.Start, ToVersionMap(context.Versions));
                bool saved = await TrySaveLiveCheckpointAsync(context.PlanHash, context.SourceFingerprint, blocked, cancellationToken).ConfigureAwait(false);
                string? reason = saved ? context.Result.BlockingReason : "The checkpoint watermark is ahead of this run; it was not advanced or saved.";
                return new IncrementalCompletion(context.Start, false, saved, reason, false);
            }

            IncrementalCursor candidate = context.Window.UpperBoundInclusive;
            if (candidate.CompareTo(context.Start) <= 0)
            {
                return new IncrementalCompletion(context.Start, false, false, context.Result.BlockingReason, true);
            }

            IncrementalCheckpoint checkpoint = new IncrementalCheckpoint(context.PlanHash, context.SourceFingerprint, candidate, ToVersionMap(context.Versions));
            bool savedCheckpoint = await TrySaveLiveCheckpointAsync(context.PlanHash, context.SourceFingerprint, checkpoint, cancellationToken).ConfigureAwait(false);
            if (!savedCheckpoint)
            {
                return new IncrementalCompletion(context.Start, false, false, "The checkpoint watermark is ahead of this run; it was not advanced or saved.", false);
            }

            return new IncrementalCompletion(candidate, true, true, null, true);
        }

        /// <summary>Runs an approved historical backfill range. It never advances the live watermark.</summary>
        /// <param name="plan">Incremental plan supplying mappings and verification policy.</param>
        /// <param name="source">Incremental source adapter.</param>
        /// <param name="target">Target adapter.</param>
        /// <param name="backfill">Approved historical range.</param>
        /// <param name="options">Run options.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <param name="progress">Optional progress reporter.</param>
        /// <returns>The backfill summary.</returns>
        public async Task<IncrementalBackfillSummary> RunBackfillAsync(
            IncrementalPlan plan,
            IIncrementalSourceAdapter source,
            ITargetAdapter target,
            IncrementalBackfillPlan backfill,
            IncrementalRunOptions options,
            CancellationToken cancellationToken,
            IProgress<IncrementalProgress>? progress = null)
        {
            if (backfill == null)
            {
                throw new ArgumentNullException(nameof(backfill));
            }

            ValidateRunArguments(plan, source, target, options);
            BackfillRunState state = await PrepareBackfillRunAsync(plan, source, target, backfill, options, cancellationToken).ConfigureAwait(false);

            await ProcessBackfillPartitionsAsync(state, progress, cancellationToken).ConfigureAwait(false);

            return await FinalizeBackfillAsync(state, options, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Finalizes a backfill run, building its summary without advancing the live watermark.</summary>
        private async Task<IncrementalBackfillSummary> FinalizeBackfillAsync(BackfillRunState state, IncrementalRunOptions options, CancellationToken cancellationToken)
        {
            EnsureBackfillCompleted(state, options);

            IncrementalCursor? liveWatermarkAfter = null;
            if (options.AllowResume)
            {
                IncrementalCheckpoint? after = await checkpointStore.LoadIncrementalAsync(state.Plan.ComputePlanHash(), state.SourceFingerprint, cancellationToken).ConfigureAwait(false);
                if (after != null)
                {
                    liveWatermarkAfter = after.Watermark;
                }
            }

            PartitionTotals totals = PartitionTotals.FromPartitions(state.ProcessedPartitions);
            bool runCompleted = options.DryRun
                ? state.FinishedAll && state.BlockingReason == null
                : state.Completed || (state.FinishedAll && state.BlockingReason == null);

            IncrementalBackfillSummarySpec spec = new IncrementalBackfillSummarySpec
            {
                PlanName = state.Plan.Migration.Name,
                BackfillHash = state.BackfillHash,
                SourceFingerprint = state.SourceFingerprint,
                StartExclusive = state.Backfill.StartExclusive,
                EndInclusive = state.Backfill.EndInclusive,
                PartitionsTotal = state.Windows.Count,
                PartitionsCompleted = options.DryRun ? state.ProcessedPartitions.Count : state.CompletedPartitions.Count,
                PartitionsFailed = state.PartitionsFailed,
                RecordsRead = totals.RecordsRead,
                Written = totals.Written,
                Skipped = totals.Skipped,
                Quarantined = totals.Quarantined,
                Failed = totals.Failed,
                Unresolved = totals.Unresolved,
                Tombstones = totals.Tombstones,
                Completed = runCompleted,
                Canceled = false,
                DryRun = options.DryRun,
                VerificationSucceeded = options.DryRun || state.LastVerified,
                CheckpointSaved = state.CheckpointSaved,
                LiveWatermarkBefore = state.LiveWatermarkBefore,
                LiveWatermarkAfter = liveWatermarkAfter,
                BlockingReason = state.BlockingReason,
                Rows = state.Rows,
                TombstoneRows = state.TombstoneRows,
                Partitions = state.ProcessedPartitions
            };

            return new IncrementalBackfillSummary(spec);
        }

        /// <summary>Records that an applied backfill must have reached the approved end.</summary>
        private static void EnsureBackfillCompleted(BackfillRunState state, IncrementalRunOptions options)
        {
            if (!options.DryRun && !state.FinishedAll && state.BlockingReason == null)
            {
                state.BlockingReason = "The backfill did not reach the end of the approved range.";
            }
        }

        /// <summary>Validates and prepares a backfill run, restoring any prior checkpoint.</summary>
        private async Task<BackfillRunState> PrepareBackfillRunAsync(
            IncrementalPlan plan,
            IIncrementalSourceAdapter source,
            ITargetAdapter target,
            IncrementalBackfillPlan backfill,
            IncrementalRunOptions options,
            CancellationToken cancellationToken)
        {
            string backfillHash = backfill.ComputeBackfillHash();
            string sourceFingerprint = await source.GetFingerprintAsync(cancellationToken).ConfigureAwait(false);
            AssertBackfillIdentities(backfill, options, sourceFingerprint, plan);
            AssertBackfillReadBack(plan, target);

            IncrementalCursor? liveWatermarkBefore = null;
            IncrementalBackfillCheckpoint? checkpoint = null;
            if (options.AllowResume)
            {
                IncrementalCheckpoint? liveCheckpoint = await checkpointStore.LoadIncrementalAsync(plan.ComputePlanHash(), sourceFingerprint, cancellationToken).ConfigureAwait(false);
                if (liveCheckpoint != null)
                {
                    liveWatermarkBefore = liveCheckpoint.Watermark;
                }

                checkpoint = await checkpointStore.LoadBackfillAsync(backfillHash, sourceFingerprint, cancellationToken).ConfigureAwait(false);
            }

            return BuildBackfillState(plan, source, target, backfill, backfillHash, sourceFingerprint, options, liveWatermarkBefore, checkpoint);
        }

        /// <summary>Requires an approved backfill, matching fingerprints and optional plan hash.</summary>
        private static void AssertBackfillIdentities(
            IncrementalBackfillPlan backfill,
            IncrementalRunOptions options,
            string sourceFingerprint,
            IncrementalPlan plan)
        {
            if (!backfill.Approved)
            {
                throw new IncrementalBackfillNotApprovedException("The backfill plan was not approved. Set Approved to true only after an operator approves this exact range.");
            }

            if (!string.IsNullOrWhiteSpace(options.ExpectedSourceFingerprint) && !string.Equals(options.ExpectedSourceFingerprint, sourceFingerprint, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Source fingerprint does not match the expected fingerprint. Revalidation is required.");
            }

            if (!options.DryRun)
            {
                if (string.IsNullOrWhiteSpace(options.ExpectedSourceFingerprint))
                {
                    throw new InvalidOperationException("An expected source fingerprint is required for backfill apply runs.");
                }

                if (!string.IsNullOrWhiteSpace(options.ExpectedPlanHash) && !string.Equals(options.ExpectedPlanHash, plan.ComputePlanHash(), StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("Plan hash does not match the expected plan hash. Revalidation is required.");
                }
            }
        }

        /// <summary>Requires read-back support when the plan demands verification.</summary>
        private static void AssertBackfillReadBack(IncrementalPlan plan, ITargetAdapter target)
        {
            if (plan.Settings.RequireReadBackVerification && !target.Capabilities.CanReadBack)
            {
                throw new IncrementalVerificationUnsupportedException("The target does not support read-back, so a watermark or backfill partition cannot be verified.");
            }
        }

        /// <summary>Builds backfill run state, restoring completed partitions and the resume index.</summary>
        private static BackfillRunState BuildBackfillState(
            IncrementalPlan plan,
            IIncrementalSourceAdapter source,
            ITargetAdapter target,
            IncrementalBackfillPlan backfill,
            string backfillHash,
            string sourceFingerprint,
            IncrementalRunOptions options,
            IncrementalCursor? liveWatermarkBefore,
            IncrementalBackfillCheckpoint? checkpoint)
        {
            List<IncrementalWindow> windows = BuildPartitions(backfill);
            IncrementalCursor lastEnd = checkpoint == null ? backfill.StartExclusive : checkpoint.LastCompletedPartitionEnd;
            List<IncrementalBackfillPartitionResult> completedPartitions = checkpoint == null
                ? new List<IncrementalBackfillPartitionResult>()
                : new List<IncrementalBackfillPartitionResult>(checkpoint.CompletedPartitions);
            bool completed = false;
            if (checkpoint != null)
            {
                completed = checkpoint.Completed;
            }

            BackfillRunState state = new BackfillRunState
            {
                Plan = plan,
                Backfill = backfill,
                PlanSource = source,
                Target = target,
                BackfillHash = backfillHash,
                SourceFingerprint = sourceFingerprint,
                Options = options,
                Windows = windows,
                LastEnd = lastEnd,
                Versions = LoadVersions(checkpoint == null ? null : checkpoint.AppliedVersions),
                Completed = completed,
                CompletedPartitions = completedPartitions,
                ProcessedPartitions = new List<IncrementalBackfillPartitionResult>(completedPartitions),
                LiveWatermarkBefore = liveWatermarkBefore,
                StartIndex = 0
            };

            for (int i = 0; i < windows.Count; i++)
            {
                if (windows[i].UpperBoundInclusive.CompareTo(lastEnd) <= 0)
                {
                    state.StartIndex = i + 1;
                }
                else
                {
                    break;
                }
            }

            return state;
        }

        /// <summary>Processes every remaining backfill partition, checkpointing each verified partition.</summary>
        private async Task ProcessBackfillPartitionsAsync(BackfillRunState state, IProgress<IncrementalProgress>? progress, CancellationToken cancellationToken)
        {
            for (int index = state.StartIndex; index < state.Windows.Count; index++)
            {
                IncrementalWindow window = state.Windows[index];
                WindowProcessingResult result = await ProcessWindowAsync(
                    new WindowContext(state.Plan, state.PlanSource, state.Target, DataMap.Create(state.Plan.Migration.Mappings), state.Options.DryRun),
                    window,
                    state.Versions,
                    state.Options.DryRun,
                    index,
                    cancellationToken,
                    progress).ConfigureAwait(false);

                state.ProcessedPartitions.Add(new IncrementalBackfillPartitionResult(
                    index,
                    window.LowerBoundExclusive,
                    window.UpperBoundInclusive,
                    result.RecordsRead,
                    result.Written,
                    result.Skipped,
                    result.Quarantined,
                    result.Failed,
                    result.Unresolved,
                    result.Tombstones,
                    state.Options.DryRun || result.Verified,
                    false));
                state.LastVerified = state.Options.DryRun || result.Verified;
                state.Rows.AddRange(result.Rows);
                state.TombstoneRows.AddRange(result.TombstoneRows);

                if (state.Options.DryRun)
                {
                    continue;
                }

                if (!result.Verified)
                {
                    await BlockPartitionAsync(state, "Target read-back verification failed in partition " + index + "; the backfill checkpoint was not advanced.", cancellationToken).ConfigureAwait(false);
                    break;
                }

                if (result.Blocking)
                {
                    await BlockPartitionAsync(state, "Rows in partition " + index + " failed or remain unresolved; the backfill checkpoint was not advanced.", cancellationToken).ConfigureAwait(false);
                    break;
                }

                await AdvancePartitionAsync(state, index, window, result, cancellationToken).ConfigureAwait(false);
                if (state.Completed)
                {
                    state.FinishedAll = true;
                    break;
                }
            }

            if (!state.BlockedRun)
            {
                state.FinishedAll = true;
            }
        }

        /// <summary>Records a blocked partition without advancing the backfill checkpoint.</summary>
        private async Task BlockPartitionAsync(BackfillRunState state, string reason, CancellationToken cancellationToken)
        {
            state.PartitionsFailed++;
            state.BlockingReason = reason;
            state.BlockedRun = true;
            await SaveBackfillCheckpointAsync(state.BackfillHash, state.SourceFingerprint, state.LastEnd, state.Versions, state.Completed, state.CompletedPartitions, cancellationToken).ConfigureAwait(false);
            state.CheckpointSaved = true;
        }

        /// <summary>Advances the backfill checkpoint by one fully verified partition.</summary>
        private async Task AdvancePartitionAsync(BackfillRunState state, int index, IncrementalWindow window, WindowProcessingResult result, CancellationToken cancellationToken)
        {
            IncrementalBackfillPartitionResult advanced = new IncrementalBackfillPartitionResult(
                index,
                window.LowerBoundExclusive,
                window.UpperBoundInclusive,
                result.RecordsRead,
                result.Written,
                result.Skipped,
                result.Quarantined,
                result.Failed,
                result.Unresolved,
                result.Tombstones,
                true,
                true);
            state.ProcessedPartitions[state.ProcessedPartitions.Count - 1] = advanced;
            state.CompletedPartitions.Add(advanced);
            state.LastEnd = window.UpperBoundInclusive;
            state.Completed = state.LastEnd.CompareTo(state.Backfill.EndInclusive) == 0;
            await SaveBackfillCheckpointAsync(state.BackfillHash, state.SourceFingerprint, state.LastEnd, state.Versions, state.Completed, state.CompletedPartitions, cancellationToken).ConfigureAwait(false);
            state.CheckpointSaved = true;
        }

        /// <summary>Saves a backfill checkpoint with the completed partitions and versions.</summary>
        private async Task SaveBackfillCheckpointAsync(
            string backfillHash,
            string sourceFingerprint,
            IncrementalCursor lastCompletedPartitionEnd,
            Dictionary<string, IncrementalCursor> versions,
            bool completed,
            List<IncrementalBackfillPartitionResult> completedPartitions,
            CancellationToken cancellationToken)
        {
            IncrementalBackfillCheckpoint checkpoint = new IncrementalBackfillCheckpoint(
                backfillHash,
                sourceFingerprint,
                lastCompletedPartitionEnd,
                ToVersionMap(versions),
                completed,
                completedPartitions);
            await checkpointStore.SaveBackfillAsync(checkpoint, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Validates arguments, apply mode and advertised capabilities.</summary>
        private static void ValidateRunArguments(IncrementalPlan plan, IIncrementalSourceAdapter source, ITargetAdapter target, IncrementalRunOptions options)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (plan.Migration.ApplyMode != ApplyMode.Upsert)
            {
                throw new IncrementalUnsupportedException(new IncrementalSupportReport(false, new[] { "Incremental overlap re-reads require ApplyMode.Upsert; Insert is not safe." }));
            }

            if (!target.Capabilities.CanWrite)
            {
                throw new InvalidOperationException("Target adapter '" + target.Name + "' cannot write.");
            }

            if (!target.Capabilities.CanUpsert)
            {
                throw new InvalidOperationException("Target adapter '" + target.Name + "' does not support upsert.");
            }

            IncrementalSupportReport support = IncrementalSupport.Check(source.IncrementalCapabilities);
            if (!support.IsSupported)
            {
                throw new IncrementalUnsupportedException(support);
            }
        }

        /// <summary>Requires fingerprints and the plan hash for non-dry runs.</summary>
        private static void AssertFingerprint(IncrementalRunOptions options, string sourceFingerprint, string planHash)
        {
            if (!string.IsNullOrWhiteSpace(options.ExpectedSourceFingerprint) && !string.Equals(options.ExpectedSourceFingerprint, sourceFingerprint, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Source fingerprint does not match the expected fingerprint. Revalidation is required.");
            }

            if (!string.IsNullOrWhiteSpace(options.ExpectedPlanHash) && !string.Equals(options.ExpectedPlanHash, planHash, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Plan hash does not match the expected plan hash. Revalidation is required.");
            }

            if (!options.DryRun)
            {
                if (string.IsNullOrWhiteSpace(options.ExpectedSourceFingerprint))
                {
                    throw new InvalidOperationException("An expected source fingerprint is required for incremental apply runs.");
                }

                if (string.IsNullOrWhiteSpace(options.ExpectedPlanHash))
                {
                    throw new InvalidOperationException("An expected incremental plan hash is required for apply runs.");
                }
            }
        }

        /// <summary>Computes the overlap lower bound for the current watermark.</summary>
        private static IncrementalCursor ComputeLowerBound(IncrementalCursor watermark, IncrementalSettings settings)
        {
            if (watermark.Kind == IncrementalCursorKind.TimestampUniqueKey)
            {
                if (settings.SequenceOverlap != 0)
                {
                    throw new IncrementalCursorUnstableException("SequenceOverlap must be zero for timestamp cursors.");
                }

                if (settings.Overlap == TimeSpan.Zero)
                {
                    return watermark;
                }

                DateTimeOffset lower = watermark.TimestampUtc!.Value.UtcDateTime - settings.Overlap;
                return IncrementalCursor.FromTimestamp(lower, string.Empty);
            }

            if (settings.Overlap != TimeSpan.Zero)
            {
                throw new IncrementalCursorUnstableException("Overlap must be zero for monotonic sequence cursors.");
            }

            if (settings.SequenceOverlap == 0)
            {
                return watermark;
            }

            if (!long.TryParse(watermark.Sequence, NumberStyles.Integer, CultureInfo.InvariantCulture, out long current))
            {
                throw new IncrementalCursorUnstableException("The watermark sequence is not numeric, so a sequence overlap cannot be calculated.");
            }

            if (current < long.MinValue + settings.SequenceOverlap)
            {
                throw new IncrementalRetentionExpiredException("The sequence overlap reaches before the first sequence; the checkpoint or start cursor is stale.");
            }

            return IncrementalCursor.FromSequence((current - settings.SequenceOverlap).ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Throws when a window would read before the source retention boundary.</summary>
        private static void EnsureWithinRetention(IncrementalCursor lower, IncrementalSettings settings)
        {
            if (lower.CompareTo(settings.RetentionStart) < 0)
            {
                throw new IncrementalRetentionExpiredException("The incremental window starts before the source retention boundary " + settings.RetentionStart.Canonical + ". The checkpoint or start cursor is stale; run an approved backfill for the missing range instead.");
            }
        }

        /// <summary>Splits a backfill range into contiguous partitions with boundary overlap deduplicated by version.</summary>
        private static List<IncrementalWindow> BuildPartitions(IncrementalBackfillPlan backfill)
        {
            if (backfill.PartitionCount == 1)
            {
                return new List<IncrementalWindow> { new IncrementalWindow(backfill.StartExclusive, backfill.EndInclusive) };
            }

            if (backfill.StartExclusive.Kind == IncrementalCursorKind.TimestampUniqueKey)
            {
                return BuildTimestampPartitions(backfill);
            }

            return BuildSequencePartitions(backfill);
        }

        /// <summary>Builds timestamp-based backfill partitions.</summary>
        private static List<IncrementalWindow> BuildTimestampPartitions(IncrementalBackfillPlan backfill)
        {
            long startTicks = backfill.StartExclusive.TimestampUtc!.Value.Ticks;
            long endTicks = backfill.EndInclusive.TimestampUtc!.Value.Ticks;
            decimal span = (decimal)endTicks - startTicks;
            if (span < backfill.PartitionCount)
            {
                throw new InvalidOperationException("The backfill range is too small for the requested partition count.");
            }

            decimal step = span / backfill.PartitionCount;
            List<IncrementalWindow> windows = new List<IncrementalWindow>(backfill.PartitionCount);
            for (int i = 0; i < backfill.PartitionCount; i++)
            {
                windows.Add(CreateTimestampPartition(backfill, i, startTicks, endTicks, step));
            }

            return windows;
        }

        /// <summary>Creates one timestamp-based backfill partition.</summary>
        private static IncrementalWindow CreateTimestampPartition(IncrementalBackfillPlan backfill, int index, long startTicks, long endTicks, decimal step)
        {
            PartitionBoundsStatus status = GetPartitionBounds(index, backfill.PartitionCount, startTicks, endTicks, step, out long lowerTicks, out long upperTicks);
            if (status == PartitionBoundsStatus.NotIncreasing)
            {
                throw new InvalidOperationException("The backfill partition boundaries are not strictly increasing.");
            }

            if (status == PartitionBoundsStatus.ExceedsEnd)
            {
                throw new InvalidOperationException("The backfill partition boundaries exceed the range end.");
            }

            IncrementalCursor lower = index == 0 ? backfill.StartExclusive : IncrementalCursor.FromTimestamp(new DateTimeOffset(lowerTicks, TimeSpan.Zero), string.Empty);
            IncrementalCursor upper = index == backfill.PartitionCount - 1
                ? backfill.EndInclusive
                : IncrementalCursor.FromTimestamp(new DateTimeOffset(upperTicks, TimeSpan.Zero), MaxTieBreaker);
            return new IncrementalWindow(lower, upper);
        }

        /// <summary>Computes and validates the inclusive bounds of a timestamp partition.</summary>
        private static PartitionBoundsStatus GetTimestampBounds(IncrementalBackfillPlan backfill, int index, long startTicks, long endTicks, decimal step, out long lowerTicks, out long upperTicks)
        {
            long previousUpper = index == 0 ? startTicks : (long)Math.Truncate(startTicks + step * (index - 1));
            lowerTicks = index == 0 ? startTicks : (long)Math.Truncate(startTicks + step * index);
            upperTicks = index == backfill.PartitionCount - 1 ? endTicks : (long)Math.Truncate(startTicks + step * (index + 1));
            if (index > 0 && lowerTicks <= previousUpper)
            {
                return PartitionBoundsStatus.NotIncreasing;
            }

            if (upperTicks <= lowerTicks)
            {
                upperTicks = lowerTicks + 1;
            }

            if (upperTicks > endTicks && index != backfill.PartitionCount - 1)
            {
                return PartitionBoundsStatus.ExceedsEnd;
            }

            return PartitionBoundsStatus.Valid;
        }

        /// <summary>Builds sequence-based backfill partitions.</summary>
        private static List<IncrementalWindow> BuildSequencePartitions(IncrementalBackfillPlan backfill)
        {
            if (!long.TryParse(backfill.StartExclusive.Sequence, NumberStyles.Integer, CultureInfo.InvariantCulture, out long startSequence) ||
                !long.TryParse(backfill.EndInclusive.Sequence, NumberStyles.Integer, CultureInfo.InvariantCulture, out long endSequence))
            {
                throw new InvalidOperationException("A non-numeric monotonic sequence cannot be partitioned; use partitionCount 1.");
            }

            decimal span = (decimal)endSequence - startSequence;
            if (span < backfill.PartitionCount)
            {
                throw new InvalidOperationException("The backfill range is too small for the requested partition count.");
            }

            decimal step = span / backfill.PartitionCount;
            List<IncrementalWindow> windows = new List<IncrementalWindow>(backfill.PartitionCount);
            for (int i = 0; i < backfill.PartitionCount; i++)
            {
                windows.Add(CreateSequencePartition(backfill, i, startSequence, endSequence, step));
            }

            return windows;
        }

        /// <summary>Creates one sequence-based backfill partition.</summary>
        private static IncrementalWindow CreateSequencePartition(IncrementalBackfillPlan backfill, int index, long startSequence, long endSequence, decimal step)
        {
            PartitionBoundsStatus status = GetSequenceBounds(backfill, index, startSequence, endSequence, step, out long lower, out long upper);
            if (status == PartitionBoundsStatus.NotIncreasing)
            {
                throw new InvalidOperationException("The backfill partition boundaries are not strictly increasing.");
            }

            if (status == PartitionBoundsStatus.ExceedsEnd)
            {
                throw new InvalidOperationException("The backfill partition boundaries exceed the range end.");
            }

            IncrementalCursor lowerCursor = index == 0 ? backfill.StartExclusive : IncrementalCursor.FromSequence(lower.ToString(CultureInfo.InvariantCulture));
            IncrementalCursor upperCursor = index == backfill.PartitionCount - 1
                ? backfill.EndInclusive
                : IncrementalCursor.FromSequence(upper.ToString(CultureInfo.InvariantCulture));
            return new IncrementalWindow(lowerCursor, upperCursor);
        }

        /// <summary>Computes and validates the inclusive bounds of a sequence partition.</summary>
        private static PartitionBoundsStatus GetSequenceBounds(IncrementalBackfillPlan backfill, int index, long startSequence, long endSequence, decimal step, out long lower, out long upper)
        {
            long previousLower = index == 0 ? startSequence : (long)Math.Truncate(startSequence + step * (index - 1));
            lower = index == 0 ? startSequence : (long)Math.Truncate(startSequence + step * index);
            upper = index == backfill.PartitionCount - 1 ? endSequence : (long)Math.Truncate(startSequence + step * (index + 1));
            if (index > 0 && lower <= previousLower)
            {
                return PartitionBoundsStatus.NotIncreasing;
            }

            if (upper <= lower)
            {
                upper = lower + 1;
            }

            if (upper > endSequence && index != backfill.PartitionCount - 1)
            {
                return PartitionBoundsStatus.ExceedsEnd;
            }

            return PartitionBoundsStatus.Valid;
        }

        /// <summary>Result of validating a partition's inclusive bounds.</summary>
        private enum PartitionBoundsStatus
        {
            Valid,
            NotIncreasing,
            ExceedsEnd
        }

        /// <summary>Processes one window and returns exact per-record accounting plus verification state.</summary>
        private static async Task<WindowProcessingResult> ProcessWindowAsync(
            WindowContext context,
            IncrementalWindow window,
            Dictionary<string, IncrementalCursor> versions,
            bool dryRun,
            int windowIndex,
            CancellationToken cancellationToken,
            IProgress<IncrementalProgress>? progress)
        {
            WindowProcessingResult result = new WindowProcessingResult();
            Dictionary<string, IncrementalCursor> windowCursors = new Dictionary<string, IncrementalCursor>(StringComparer.Ordinal);
            Dictionary<string, string> windowHashes = new Dictionary<string, string>(StringComparer.Ordinal);
            Dictionary<string, JsonObject> writtenRows = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
            IncrementalCursor? previous = null;

            await foreach (IncrementalRecord record in context.Source.ReadWindowAsync(window, cancellationToken).ConfigureAwait(false))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (record == null)
                {
                    throw new InvalidOperationException("Source adapter returned a null incremental record.");
                }

                if (previous != null && record.Cursor.CompareTo(previous) < 0)
                {
                    throw new IncrementalCursorUnstableException("Source returned records out of cursor order at " + record.Cursor.Canonical + ".");
                }

                previous = record.Cursor;
                await ProcessIncrementalRecordAsync(context, window, record, versions, windowCursors, windowHashes, writtenRows, result, windowIndex, progress, cancellationToken).ConfigureAwait(false);
            }

            if (dryRun)
            {
                result.Verified = true;
            }
            else
            {
                result.Verified = await VerifyWrittenRowsAsync(context.Plan.Migration, context.Target, writtenRows, cancellationToken).ConfigureAwait(false);
            }

            if (result.Blocking)
            {
                result.BlockingReason = result.Failed + " failed, " + result.Unresolved + " unresolved and " + result.Quarantined + " quarantined row(s) block the watermark.";
            }

            return result;
        }

        /// <summary>Validates one record inside the window and applies it, a tombstone, or skips it.</summary>
        private static async Task ProcessIncrementalRecordAsync(
            WindowContext context,
            IncrementalWindow window,
            IncrementalRecord record,
            Dictionary<string, IncrementalCursor> versions,
            Dictionary<string, IncrementalCursor> windowCursors,
            Dictionary<string, string> windowHashes,
            Dictionary<string, JsonObject> writtenRows,
            WindowProcessingResult result,
            int windowIndex,
            IProgress<IncrementalProgress>? progress,
            CancellationToken cancellationToken)
        {
            if (record.Cursor.Kind != window.UpperBoundInclusive.Kind)
            {
                throw new IncrementalWindowViolationException("Source returned a cursor with a different policy inside the window.");
            }

            if (!window.Contains(record.Cursor))
            {
                throw new IncrementalWindowViolationException("Source returned " + record.Cursor.Canonical + " outside the requested window.");
            }

            result.RecordsRead++;

            if (TryHandleDuplicate(record, windowCursors, windowHashes, result))
            {
                return;
            }

            if (record.IsTombstone)
            {
                ApplyTombstone(record, versions, result);
                return;
            }

            if (TrySkipStale(record, versions, result))
            {
                return;
            }

            await ApplyRecordAsync(context, record, versions, result, writtenRows, cancellationToken).ConfigureAwait(false);
            if (progress != null)
            {
                progress.Report(new IncrementalProgress { RecordsProcessed = result.RecordsRead, WindowIndex = windowIndex });
            }
        }

        /// <summary>Tracks and dedupes records within a window, returning true when the record is a duplicate page.</summary>
        private static bool TryHandleDuplicate(IncrementalRecord record, Dictionary<string, IncrementalCursor> windowCursors, Dictionary<string, string> windowHashes, WindowProcessingResult result)
        {
            string sourceId = record.SourceId;
            string hash = HashPayload(record.Data);
            if (!windowCursors.TryGetValue(sourceId, out IncrementalCursor? seenCursor))
            {
                windowCursors[sourceId] = record.Cursor;
                windowHashes[sourceId] = hash;
                return false;
            }

            if (seenCursor.CompareTo(record.Cursor) == 0)
            {
                if (!string.Equals(windowHashes[sourceId], hash, StringComparison.Ordinal))
                {
                    throw new IncrementalCursorUnstableException("Source returned version " + record.Cursor.Canonical + " for source id " + sourceId + " with different payloads.");
                }

                result.Skipped++;
                return true;
            }

            if (record.Cursor.CompareTo(seenCursor) < 0)
            {
                throw new IncrementalCursorUnstableException("Source returned records out of cursor order for source id " + sourceId + ".");
            }

            windowCursors[sourceId] = record.Cursor;
            windowHashes[sourceId] = hash;
            return false;
        }

        /// <summary>Applies an explicit tombstone without deleting anything.</summary>
        private static void ApplyTombstone(IncrementalRecord record, Dictionary<string, IncrementalCursor> versions, WindowProcessingResult result)
        {
            if (versions.TryGetValue(record.SourceId, out IncrementalCursor? applied) && applied.CompareTo(record.Cursor) >= 0)
            {
                result.Skipped++;
                return;
            }

            versions[record.SourceId] = record.Cursor;
            result.Tombstones++;
            result.TombstoneRows.Add(new RowResult(record.SourceId, null, RowOutcome.Skipped, "tombstone-reported", "Explicit tombstone reported; not deleted.", null));
        }

        /// <summary>Returns true when the record is at or before the applied version and was skipped.</summary>
        private static bool TrySkipStale(IncrementalRecord record, Dictionary<string, IncrementalCursor> versions, WindowProcessingResult result)
        {
            if (!versions.TryGetValue(record.SourceId, out IncrementalCursor? applied))
            {
                return false;
            }

            int comparison = applied.CompareTo(record.Cursor);
            if (comparison == 0)
            {
                result.Skipped++;
                return true;
            }

            if (comparison > 0)
            {
                result.Skipped++;
                return true;
            }

            return false;
        }

        /// <summary>Maps and applies one record, recording its outcome and version.</summary>
        private static async Task ApplyRecordAsync(
            WindowContext context,
            IncrementalRecord record,
            Dictionary<string, IncrementalCursor> versions,
            WindowProcessingResult result,
            Dictionary<string, JsonObject> writtenRows,
            CancellationToken cancellationToken)
        {
            MapResult mapped = RecordMapper.Map(context.DataMap, record.Data);
            JsonObject? targetRow = mapped.Success && mapped.Target != null ? mapped.Target : null;
            RowResult rowResult = targetRow == null
                ? new RowResult(record.SourceId, null, RowOutcome.Failed, "mapping-error", "Mapping failed.", null)
                : await MigrationEngine.ApplyMappedAsync(record.Record, targetRow, context.Plan.Migration, context.Target, context.DryRun, reapplyExisting: true, cancellationToken).ConfigureAwait(false);
            RecordOutcome(record, rowResult, targetRow, versions, result, writtenRows);
        }

        /// <summary>Records one row outcome, its version and any written row for verification.</summary>
        private static void RecordOutcome(
            IncrementalRecord record,
            RowResult rowResult,
            JsonObject? targetRow,
            Dictionary<string, IncrementalCursor> versions,
            WindowProcessingResult result,
            Dictionary<string, JsonObject> writtenRows)
        {
            switch (rowResult.Outcome)
            {
                case RowOutcome.Written:
                    result.Written++;
                    writtenRows[record.SourceId] = targetRow!;
                    versions[record.SourceId] = record.Cursor;
                    break;
                case RowOutcome.Skipped:
                    if (!string.Equals(rowResult.ReasonCode, "dry-run", StringComparison.Ordinal))
                    {
                        versions[record.SourceId] = record.Cursor;
                    }

                    result.Skipped++;
                    break;
                case RowOutcome.Quarantined:
                    result.Quarantined++;
                    result.Blocking = true;
                    break;
                case RowOutcome.Failed:
                    result.Failed++;
                    result.Blocking = true;
                    break;
                case RowOutcome.Unresolved:
                    result.Unresolved++;
                    result.Blocking = true;
                    break;
                default:
                    throw new InvalidOperationException("Unexpected row outcome " + rowResult.Outcome + " for source id " + record.SourceId + ".");
            }

            result.Rows.Add(rowResult);
        }

        /// <summary>Reads back every written row and compares it to the mapped row.</summary>
        private static async Task<bool> VerifyWrittenRowsAsync(MigrationPlan plan, ITargetAdapter target, Dictionary<string, JsonObject> writtenRows, CancellationToken cancellationToken)
        {
            foreach (JsonObject writtenRow in writtenRows.Values)
            {
                string? targetKey = MigrationEngine.TryReadString(writtenRow, plan.TargetKeyField);
                if (string.IsNullOrWhiteSpace(targetKey))
                {
                    return false;
                }

                JsonObject? found = await target.FindByKeyAsync(targetKey, cancellationToken).ConfigureAwait(false);
                if (found == null || !JsonNode.DeepEquals(found, writtenRow))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Saves a live checkpoint unless the stored watermark is already ahead.</summary>
        private async Task<bool> TrySaveLiveCheckpointAsync(string planHash, string sourceFingerprint, IncrementalCheckpoint checkpoint, CancellationToken cancellationToken)
        {
            IncrementalCheckpoint? existing = await checkpointStore.LoadIncrementalAsync(planHash, sourceFingerprint, cancellationToken).ConfigureAwait(false);
            if (existing != null && existing.Watermark.CompareTo(checkpoint.Watermark) > 0)
            {
                return false;
            }

            await checkpointStore.SaveIncrementalAsync(checkpoint, cancellationToken).ConfigureAwait(false);
            return true;
        }

        /// <summary>Converts applied cursors to the canonical checkpoint dictionary.</summary>
        private static Dictionary<string, string> ToVersionMap(Dictionary<string, IncrementalCursor> versions)
        {
            return versions.ToDictionary(entry => entry.Key, entry => entry.Value.Canonical, StringComparer.Ordinal);
        }

        /// <summary>Loads applied versions from a checkpoint, or returns an empty map.</summary>
        private static Dictionary<string, IncrementalCursor> LoadVersions(IReadOnlyDictionary<string, string>? appliedVersions)
        {
            if (appliedVersions == null)
            {
                return new Dictionary<string, IncrementalCursor>(StringComparer.Ordinal);
            }

            return appliedVersions.ToDictionary(entry => entry.Key, entry => IncrementalCursor.Parse(entry.Value), StringComparer.Ordinal);
        }

        /// <summary>Hashes a payload for duplicate-page detection without retaining the payload.</summary>
        private static string HashPayload(JsonObject data)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(data.ToJsonString())));
        }

        private sealed class WindowContext
        {
            public WindowContext(IncrementalPlan plan, IIncrementalSourceAdapter source, ITargetAdapter target, DataMap dataMap, bool dryRun)
            {
                Plan = plan;
                Source = source;
                Target = target;
                DataMap = dataMap;
                DryRun = dryRun;
            }

            public IncrementalPlan Plan { get; }

            public IIncrementalSourceAdapter Source { get; }

            public ITargetAdapter Target { get; }

            public DataMap DataMap { get; }

            public bool DryRun { get; }
        }

        private sealed class IncrementalRunContext
        {
            public IncrementalPlan Plan { get; set; } = null!;

            public string PlanHash { get; set; } = string.Empty;

            public string SourceFingerprint { get; set; } = string.Empty;

            public IncrementalCursor Start { get; set; } = null!;

            public Dictionary<string, IncrementalCursor> Versions { get; set; } = new Dictionary<string, IncrementalCursor>(StringComparer.Ordinal);

            public IncrementalRunOptions Options { get; set; } = null!;

            public IncrementalWindow Window { get; set; } = null!;

            public WindowProcessingResult Result { get; set; } = new WindowProcessingResult();

            public bool Resumed { get; set; }
        }

        private sealed class IncrementalCompletion
        {
            public IncrementalCompletion(IncrementalCursor watermarkAfter, bool advanced, bool checkpointSaved, string? blockingReason, bool completed)
            {
                WatermarkAfter = watermarkAfter;
                Advanced = advanced;
                CheckpointSaved = checkpointSaved;
                BlockingReason = blockingReason;
                Completed = completed;
            }

            public IncrementalCursor WatermarkAfter { get; }

            public bool Advanced { get; }

            public bool CheckpointSaved { get; }

            public string? BlockingReason { get; }

            public bool Completed { get; }
        }

        private sealed class BackfillRunState
        {
            public IncrementalPlan Plan { get; set; } = null!;

            public IncrementalBackfillPlan Backfill { get; set; } = null!;

            public string BackfillHash { get; set; } = string.Empty;

            public string SourceFingerprint { get; set; } = string.Empty;

            public IncrementalRunOptions Options { get; set; } = null!;

            public List<IncrementalWindow> Windows { get; set; } = new List<IncrementalWindow>();

            public IncrementalCursor LastEnd { get; set; } = null!;

            public Dictionary<string, IncrementalCursor> Versions { get; set; } = new Dictionary<string, IncrementalCursor>(StringComparer.Ordinal);

            public bool Completed { get; set; }

            public List<IncrementalBackfillPartitionResult> CompletedPartitions { get; set; } = new List<IncrementalBackfillPartitionResult>();

            public List<IncrementalBackfillPartitionResult> ProcessedPartitions { get; set; } = new List<IncrementalBackfillPartitionResult>();

            public int StartIndex { get; set; }

            public int PartitionsFailed { get; set; }

            public string? BlockingReason { get; set; }

            public bool CheckpointSaved { get; set; }

            public bool FinishedAll { get; set; }

            public bool BlockedRun { get; set; }

            public bool LastVerified { get; set; } = true;

            public IncrementalCursor? LiveWatermarkBefore { get; set; }

            public List<RowResult> Rows { get; set; } = new List<RowResult>();

            public List<RowResult> TombstoneRows { get; set; } = new List<RowResult>();

            public ITargetAdapter Target { get; set; } = null!;

            public IIncrementalSourceAdapter PlanSource { get; set; } = null!;
        }

        private sealed class WindowProcessingResult
        {
            public WindowProcessingResult()
            {
                RecordsRead = 0;
                Written = 0;
                Skipped = 0;
                Quarantined = 0;
                Failed = 0;
                Unresolved = 0;
                Tombstones = 0;
                Verified = false;
                Blocking = false;
                BlockingReason = null;
                Rows = new List<RowResult>();
                TombstoneRows = new List<RowResult>();
            }

            public int RecordsRead { get; internal set; }

            public int Written { get; internal set; }

            public int Skipped { get; internal set; }

            public int Quarantined { get; internal set; }

            public int Failed { get; internal set; }

            public int Unresolved { get; internal set; }

            public int Tombstones { get; internal set; }

            public bool Verified { get; set; }

            public bool Blocking { get; internal set; }

            public string? BlockingReason { get; set; }

            public List<RowResult> Rows { get; }

            public List<RowResult> TombstoneRows { get; }
        }

        private struct PartitionTotals
        {
            public int Failed;

            public int Quarantined;

            public int RecordsRead;

            public int Skipped;

            public int Tombstones;

            public int Unresolved;

            public int Written;

            public static PartitionTotals FromPartitions(List<IncrementalBackfillPartitionResult> partitions)
            {
                PartitionTotals totals = new PartitionTotals();
                for (int i = 0; i < partitions.Count; i++)
                {
                    IncrementalBackfillPartitionResult partition = partitions[i];
                    totals.RecordsRead += partition.RecordsRead;
                    totals.Written += partition.Written;
                    totals.Skipped += partition.Skipped;
                    totals.Quarantined += partition.Quarantined;
                    totals.Failed += partition.Failed;
                    totals.Unresolved += partition.Unresolved;
                    totals.Tombstones += partition.Tombstones;
                }

                return totals;
            }
        }
    }
}