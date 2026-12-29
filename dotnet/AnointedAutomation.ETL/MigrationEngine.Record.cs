// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{
    /// <summary>Options controlling a migration run.</summary>
    public sealed class MigrationOptions
    {
        /// <summary>Creates options.</summary>
        public MigrationOptions(int batchSize = 500, bool dryRun = false, string? resumeAfterSourceKey = null)
        {
            if (batchSize < 1) { throw new ArgumentOutOfRangeException(nameof(batchSize)); }
            BatchSize = batchSize;
            DryRun = dryRun;
            ResumeAfterSourceKey = resumeAfterSourceKey;
        }

        /// <summary>Max records per write batch.</summary>
        public int BatchSize { get; }
        /// <summary>When true, no target writes are committed.</summary>
        public bool DryRun { get; }
        /// <summary>When set, skips source rows until after this key (deterministic resume).</summary>
        public string? ResumeAfterSourceKey { get; }
    }

    /// <summary>Summary of a run.</summary>
    public sealed class MigrationSummary
    {
        /// <summary>Creates summary.</summary>
        public MigrationSummary(IReadOnlyList<RecordOutcome> outcomes)
        {
            Outcomes = outcomes ?? throw new ArgumentNullException(nameof(outcomes));
            foreach (RecordOutcome o in outcomes)
            {
                switch (o.Kind)
                {
                    case RecordOutcomeKind.Written: Written++; break;
                    case RecordOutcomeKind.WouldWrite: WouldWrite++; break;
                    case RecordOutcomeKind.Skipped: Skipped++; break;
                    case RecordOutcomeKind.Quarantined: Quarantined++; break;
                    case RecordOutcomeKind.Failed: Failed++; break;
                    case RecordOutcomeKind.UnknownOutcome: Unknown++; break;
                    default: Failed++; break;
                }
            }
        }

        /// <summary>Failed count.</summary>
        public int Failed { get; }
        /// <summary>All outcomes.</summary>
        public IReadOnlyList<RecordOutcome> Outcomes { get; }
        /// <summary>Quarantined count.</summary>
        public int Quarantined { get; }
        /// <summary>Skipped count.</summary>
        public int Skipped { get; }
        /// <summary>Total rows.</summary>
        public int Total => Outcomes.Count;
        /// <summary>Unknown-outcome count.</summary>
        public int Unknown { get; }
        /// <summary>Would-write count.</summary>
        public int WouldWrite { get; }
        /// <summary>Written count.</summary>
        public int Written { get; }
    }

    /// <summary>Runs migration from source to target with per-row accounting.</summary>
    public sealed partial class MigrationEngine
    {
        /// <summary>Runs migration.</summary>
        public static async Task<MigrationSummary> RunAsync(IRecordSource source, IRecordTarget target, MigrationOptions options, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(target);
            ArgumentNullException.ThrowIfNull(options);
            ValidateCapabilities(source, target, options);

            List<RecordOutcome> outcomes = new List<RecordOutcome>();
            await target.PrepareAsync(cancellationToken).ConfigureAwait(false);
            bool skipping = options.ResumeAfterSourceKey != null;
            List<MigrationRecord> batch = new List<MigrationRecord>(options.BatchSize);
            try
            {
                (skipping, batch) = await ReadSourceAsync(source, target, options, outcomes, cancellationToken).ConfigureAwait(false);

                if (skipping)
                {
                    throw new InvalidOperationException("Resume key was not found in source.");
                }

                await FinalizeTargetAsync(target, options, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException ex)
            {
                string range = RecordSupport.BatchRange(batch);
                string resume = options.ResumeAfterSourceKey == null ? "<none>" : options.ResumeAfterSourceKey;
                LogMessage.Warning("MigrationEngine.RunAsync cancelled; aborting target. batchKeys=" + range + " outcomes=" + outcomes.Count.ToString(CultureInfo.InvariantCulture) + " resumeAfter=" + resume, ex);
                await AbortSafeAsync(target).ConfigureAwait(false);
                throw;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                string range = RecordSupport.BatchRange(batch);
                string resume = options.ResumeAfterSourceKey == null ? "<none>" : options.ResumeAfterSourceKey;
                LogMessage.Error("MigrationEngine.RunAsync failed; aborting target. batchKeys=" + range + " outcomes=" + outcomes.Count.ToString(CultureInfo.InvariantCulture) + " resumeAfter=" + resume, ex);
                await AbortSafeAsync(target).ConfigureAwait(false);
                throw;
            }

            return new MigrationSummary(outcomes);
        }

        private static async Task AbortSafeAsync(IRecordTarget target)
        {
            try
            {
                await target.AbortAsync(CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception abortEx) when (abortEx is not OperationCanceledException)
            {
                LogMessage.Error("MigrationEngine.RunAsync target abort failed. target=" + target.GetType().Name + ".", abortEx);
            }
        }

        private static void AppendOutcomes(List<RecordOutcome> outcomes, List<MigrationRecord> batch, IReadOnlyList<RecordOutcome> batchOutcomes)
        {
            if (batchOutcomes == null) { throw new InvalidOperationException("Target returned null outcomes."); }
            if (batchOutcomes.Count != batch.Count)
            {
                throw new InvalidOperationException("Target returned " + batchOutcomes.Count.ToString(CultureInfo.InvariantCulture) + " outcomes for " + batch.Count.ToString(CultureInfo.InvariantCulture) + " records.");
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < batchOutcomes.Count; i++)
            {
                RecordOutcome outcome = batchOutcomes[i] ?? throw new InvalidOperationException("Target returned null outcome.");
                if (!string.Equals(outcome.SourceKey, batch[i].SourceKey, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("Target outcome key did not match input key at index " + i.ToString(CultureInfo.InvariantCulture) + ".");
                }
                if (!seen.Add(outcome.SourceKey))
                {
                    throw new InvalidOperationException("Target returned duplicate outcome for key.");
                }
                outcomes.Add(outcome);
            }
        }

        private static async Task FinalizeTargetAsync(IRecordTarget target, MigrationOptions options, CancellationToken cancellationToken)
        {
            if (!options.DryRun)
            {
                await target.CompleteAsync(cancellationToken).ConfigureAwait(false);
            }
            else
            {
                await target.AbortAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        private static async Task FlushBatchAsync(IRecordTarget target, MigrationOptions options, List<MigrationRecord> batch, List<RecordOutcome> outcomes, CancellationToken cancellationToken)
        {
            IReadOnlyList<RecordOutcome> batchOutcomes = await target.WriteBatchAsync(batch, options.DryRun, cancellationToken).ConfigureAwait(false);
            AppendOutcomes(outcomes, batch, batchOutcomes);
            batch.Clear();
        }

        private static async Task<(bool skipping, List<MigrationRecord> batch)> ReadSourceAsync(IRecordSource source, IRecordTarget target, MigrationOptions options, List<RecordOutcome> outcomes, CancellationToken cancellationToken)
        {
            bool skipping = options.ResumeAfterSourceKey != null;
            List<MigrationRecord> batch = new List<MigrationRecord>(options.BatchSize);
            await foreach (MigrationRecord record in source.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (skipping)
                {
                    if (string.Equals(record.SourceKey, options.ResumeAfterSourceKey, StringComparison.Ordinal))
                    {
                        skipping = false;
                    }
                    continue;
                }

                batch.Add(record);
                if (batch.Count >= options.BatchSize)
                {
                    await FlushBatchAsync(target, options, batch, outcomes, cancellationToken).ConfigureAwait(false);
                }
            }

            if (batch.Count > 0)
            {
                await FlushBatchAsync(target, options, batch, outcomes, cancellationToken).ConfigureAwait(false);
            }

            return (skipping, batch);
        }

        private static void ValidateCapabilities(IRecordSource source, IRecordTarget target, MigrationOptions options)
        {
            if (options.DryRun && !target.Capabilities.SupportsDryRun) { throw new InvalidOperationException("Target does not support dry-run."); }
            if (options.ResumeAfterSourceKey != null && !source.Capabilities.SupportsResumeByKey) { throw new InvalidOperationException("Source does not support resume by key."); }
        }
    }
}
