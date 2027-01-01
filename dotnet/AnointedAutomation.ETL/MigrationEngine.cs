// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.DataMapper;
using AnointedAutomation.DataQuality;
using AnointedAutomation.Matching;

namespace AnointedAutomation.ETL
{
    /// <summary>Options controlling a migration run.</summary>
    public sealed class MigrationRunOptions
    {
        /// <summary>Creates options.</summary>
        public MigrationRunOptions(bool dryRun, bool allowResume, string? expectedSourceFingerprint, string? expectedPlanHash = null)
            : this(dryRun, allowResume, expectedSourceFingerprint, expectedPlanHash, null)
        {
        }

        /// <summary>Creates options with quality gate rules.</summary>
        public MigrationRunOptions(bool dryRun, bool allowResume, string? expectedSourceFingerprint, string? expectedPlanHash, IReadOnlyList<QualityGateRule>? qualityGates)
        {
            DryRun = dryRun;
            AllowResume = allowResume;
            ExpectedSourceFingerprint = expectedSourceFingerprint;
            ExpectedPlanHash = expectedPlanHash;
            QualityGates = qualityGates;
        }

        /// <summary>Gets whether resume from checkpoint is allowed.</summary>
        public bool AllowResume { get; }
        /// <summary>Gets whether target writes are forbidden.</summary>
        public bool DryRun { get; }
        /// <summary>Gets expected source fingerprint for revalidation.</summary>
        public string? ExpectedSourceFingerprint { get; }
        /// <summary>Gets expected plan hash for revalidation.</summary>
        public string? ExpectedPlanHash { get; }
        /// <summary>Gets quality gate rules evaluated before target writes, when supplied.</summary>
        public IReadOnlyList<QualityGateRule>? QualityGates { get; }
    }

    /// <summary>Provider-neutral migration engine. It never performs DDL and never deletes by default.</summary>
    public sealed class MigrationEngine
    {
        private readonly ICheckpointStore checkpointStore;

        /// <summary>Creates an engine.</summary>
        /// <param name="checkpointStore">Checkpoint store.</param>
        public MigrationEngine(ICheckpointStore checkpointStore)
        {
            if (checkpointStore == null)
            {
                throw new ArgumentNullException(nameof(checkpointStore));
            }

            this.checkpointStore = checkpointStore;
        }

        /// <summary>Discovers source and target schemas/capabilities.</summary>
        public static async Task<DiscoveryReport> DiscoverAsync(ISourceAdapter source, ITargetAdapter target, CancellationToken cancellationToken)
        {
            if (source == null) { throw new ArgumentNullException(nameof(source)); }
            if (target == null) { throw new ArgumentNullException(nameof(target)); }
            DataSchema sourceSchema = await source.DiscoverSchemaAsync(cancellationToken).ConfigureAwait(false);
            DataSchema targetSchema = await target.DiscoverSchemaAsync(cancellationToken).ConfigureAwait(false);
            string fingerprint = await source.GetFingerprintAsync(cancellationToken).ConfigureAwait(false);
            return new DiscoveryReport(source.Name, source.Capabilities, sourceSchema, target.Name, target.Capabilities, targetSchema, fingerprint);
        }

        /// <summary>Runs preview/validate/dry-run or apply+verify.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Maintainability", "CA1502", Justification = "Complexity analysis: gate stream separation for PreLoad/PostLoad phases")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("StyleCopAnalyzableItem", "S3776:CognitiveComplexity", Justification = "Cognitive analysis: gate stream separation for PreLoad/PostLoad phases")]
        public async Task<RunSummary> RunAsync(MigrationPlan plan, ISourceAdapter source, ITargetAdapter target, MigrationRunOptions options, CancellationToken cancellationToken, IProgress<MigrationProgress>? progress = null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ValidateRunArgs(plan, source, target, options);
            string planHash = plan.ComputePlanHash();
            string sourceFingerprint = await source.GetFingerprintAsync(cancellationToken).ConfigureAwait(false);

            QualityGateStream? preLoadGateStream = null;
            QualityGateStream? postLoadGateStream = null;

            if (options.QualityGates != null)
            {
                preLoadGateStream = new QualityGateStream(options.QualityGates, sourceFingerprint, QualityGatePhase.PreLoad);
                postLoadGateStream = new QualityGateStream(options.QualityGates, sourceFingerprint, QualityGatePhase.PostLoad);
            }

            SourceIndex sourceIndex = await BuildSourceIndexAsync(source, plan, preLoadGateStream, cancellationToken).ConfigureAwait(false);
            if (preLoadGateStream != null)
            {
                preLoadGateStream.Complete();
                if (preLoadGateStream.HasBlockingFailure)
                {
                    return BuildBlockedSummary(plan, options, sourceFingerprint, preLoadGateStream.BuildReport(QualityGatePhase.PreLoad));
                }
            }

            AssertFingerprint(options, sourceFingerprint, planHash);
            MigrationCheckpoint? checkpoint = options.AllowResume ? await checkpointStore.LoadAsync(planHash, sourceFingerprint, cancellationToken).ConfigureAwait(false) : null;
            RunState state = CreateState(sourceIndex, checkpoint, planHash, sourceFingerprint);
            if (preLoadGateStream != null)
            {
                state.QuarantineAll = preLoadGateStream.QuarantineAll;
                foreach (string quarantinedId in preLoadGateStream.QuarantinedSourceIds)
                {
                    state.QuarantineSourceIds.Add(quarantinedId);
                }
            }

            Dictionary<string, List<int>> keyIndex = sourceIndex.KeyIndex;
            Dictionary<string, List<int>> blockIndex = sourceIndex.BlockIndex;
            List<DuplicateGroup> duplicates = sourceIndex.Duplicates;
            RecordProcessContext context = new RecordProcessContext(plan, DataMap.Create(plan.Mappings), keyIndex, blockIndex, duplicates, sourceIndex, target, options, progress, postLoadGateStream);
            context.Source = source;
            context.CheckpointStore = checkpointStore;
            context.QuarantineAll = state.QuarantineAll;
            context.QuarantineSourceIds = state.QuarantineSourceIds;

            await ProcessStreamAsync(context, state, cancellationToken).ConfigureAwait(false);
            await SaveFinalCheckpointAsync(state, cancellationToken).ConfigureAwait(false);

            if (postLoadGateStream != null)
            {
                postLoadGateStream.Complete();
            }

            RunPhase phase = options.DryRun ? RunPhase.DryRun : RunPhase.Apply;
            RunSummaryInput summaryInput = new RunSummaryInput(plan.Name, planHash, sourceFingerprint, phase, options.DryRun, checkpoint != null, sourceIndex.Count, state.Results, plan.BatchSize);
            summaryInput.QualityGateReport = postLoadGateStream == null ? null : postLoadGateStream.BuildReport(QualityGatePhase.PostLoad);
            return BuildSummary(summaryInput);
        }


        private async Task SaveFinalCheckpointAsync(RunState state, CancellationToken cancellationToken)
        {
            if (state.Results.Count == 0) { return; }
            if (state.Results.Count <= state.SavedCount && state.DirtyIndices.Count == 0) { return; }
            RowResult last = state.Results[state.Results.Count - 1];
            List<RowResult> delta = BuildCheckpointDelta(state);
            if (delta.Count == 0) { return; }
            await checkpointStore.AppendAsync(new MigrationCheckpoint(state.PlanHash, state.SourceFingerprint, last.SourceId, delta), cancellationToken).ConfigureAwait(false);
            state.SavedCount = state.Results.Count;
            state.DirtyIndices.Clear();
        }

        private static void ValidateRunArgs(MigrationPlan plan, ISourceAdapter source, ITargetAdapter target, MigrationRunOptions options)
        {
            if (plan == null) { throw new ArgumentNullException(nameof(plan)); }
            if (source == null) { throw new ArgumentNullException(nameof(source)); }
            if (target == null) { throw new ArgumentNullException(nameof(target)); }
            if (options == null) { throw new ArgumentNullException(nameof(options)); }
            ValidateCapabilities(plan, source, target);
        }

        /// <summary>Verifies target counts/readback for written rows when supported.</summary>
        public static async Task<VerificationReport> VerifyAsync(MigrationPlan plan, IReadOnlyList<RowResult> appliedRows, ITargetAdapter target, CancellationToken cancellationToken)
        {
            if (plan == null) { throw new ArgumentNullException(nameof(plan)); }
            if (appliedRows == null) { throw new ArgumentNullException(nameof(appliedRows)); }
            if (target == null) { throw new ArgumentNullException(nameof(target)); }

            VerificationCounts counts = new VerificationCounts();
            List<string> missingKeys = new List<string>();
            for (int i = 0; i < appliedRows.Count; i++)
            {
                await VerifyRowAsync(appliedRows[i], target, counts, missingKeys, cancellationToken).ConfigureAwait(false);
            }

            return new VerificationReport(counts.Written, counts.Verified, counts.Missing, missingKeys.AsReadOnly(), target.Capabilities.CanReadBack);
        }

        private static async Task VerifyRowAsync(RowResult row, ITargetAdapter target, VerificationCounts counts, List<string> missingKeys, CancellationToken cancellationToken)
        {
            if (row.Outcome != RowOutcome.Written && row.Outcome != RowOutcome.Skipped)
            {
                return;
            }

            if (row.Outcome == RowOutcome.Written)
            {
                counts.Written++;
            }

            if (string.IsNullOrWhiteSpace(row.TargetKey) || !target.Capabilities.CanReadBack)
            {
                return;
            }

            JsonObject? found = await target.FindByKeyAsync(row.TargetKey, cancellationToken).ConfigureAwait(false);
            if (found == null)
            {
                counts.Missing++;
                if (missingKeys.Count < 20)
                {
                    missingKeys.Add(row.TargetKey);
                }

                return;
            }

            counts.Verified++;
        }

        /// <summary>Verifies source/target key sets and record content using readback and canonical checksums.</summary>
        /// <param name="plan">Migration plan.</param>
        /// <param name="source">Source adapter.</param>
        /// <param name="target">Target adapter.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A report comparing every source key/record to its target readback.</returns>
        public static async Task<KeySetVerificationReport> VerifyKeySetsAsync(MigrationPlan plan, ISourceAdapter source, ITargetAdapter target, CancellationToken cancellationToken)
        {
            if (plan == null) { throw new ArgumentNullException(nameof(plan)); }
            if (source == null) { throw new ArgumentNullException(nameof(source)); }
            if (target == null) { throw new ArgumentNullException(nameof(target)); }

            DataMap dataMap = DataMap.Create(plan.Mappings);
            int sourceRecordCount = 0;
            int matchedCount = 0;
            int missingFromTargetCount = 0;
            int missingSourceKeyCount = 0;
            int checksumMismatchCount = 0;
            int mappingFailedCount = 0;
            int unverifiableCount = 0;
            List<string> missingKeys = new List<string>();
            List<string> missingSourceKeys = new List<string>();
            List<string> mismatchedKeys = new List<string>();
            bool readBackSupported = target.Capabilities.CanReadBack;

            await foreach (SourceRecord record in source.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                cancellationToken.ThrowIfCancellationRequested();
                sourceRecordCount++;

                (VerifyRecordOutcome outcome, string? targetKey) = await VerifyOneRecordAsync(plan, dataMap, record, target, readBackSupported, cancellationToken).ConfigureAwait(false);
                ApplyOutcome(outcome, targetKey, record, ref matchedCount, ref missingFromTargetCount, ref missingSourceKeyCount, ref checksumMismatchCount, ref mappingFailedCount, ref unverifiableCount, missingKeys, missingSourceKeys, mismatchedKeys);
            }

            return new KeySetVerificationReport(sourceRecordCount, matchedCount, missingFromTargetCount, missingSourceKeyCount, checksumMismatchCount, mappingFailedCount, readBackSupported, unverifiableCount, missingKeys.AsReadOnly(), missingSourceKeys.AsReadOnly(), mismatchedKeys.AsReadOnly());
        }

        private enum VerifyRecordOutcome
        {
            Unknown = 0,
            Matched = 1,
            MissingFromTarget = 2,
            ChecksumMismatch = 3,
            MappingFailed = 4,
            MissingSourceKey = 5,
            Unverifiable = 6
        }

        private static async Task<(VerifyRecordOutcome Outcome, string? TargetKey)> VerifyOneRecordAsync(MigrationPlan plan, DataMap dataMap, SourceRecord record, ITargetAdapter target, bool readBackSupported, CancellationToken cancellationToken)
        {
            string? sourceKey = TryReadString(record.Data, plan.SourceKeyField);
            if (string.IsNullOrWhiteSpace(sourceKey))
            {
                return (VerifyRecordOutcome.MissingSourceKey, null);
            }

            MapResult mapped = RecordMapper.Map(dataMap, record.Data);
            if (!mapped.Success || mapped.Target == null)
            {
                return (VerifyRecordOutcome.MappingFailed, null);
            }

            string? targetKeyFromMap = TryReadString(mapped.Target, plan.TargetKeyField);
            string targetKey;
            if (!string.IsNullOrWhiteSpace(targetKeyFromMap))
            {
                targetKey = targetKeyFromMap;
            }
            else
            {
                targetKey = sourceKey;
                mapped.Target[plan.TargetKeyField] = sourceKey;
            }

            string sourceChecksum = CanonicalChecksum(mapped.Target);

            if (!readBackSupported)
            {
                return (VerifyRecordOutcome.Unverifiable, targetKey);
            }

            JsonObject? found = await target.FindByKeyAsync(targetKey, cancellationToken).ConfigureAwait(false);
            if (found == null)
            {
                return (VerifyRecordOutcome.MissingFromTarget, targetKey);
            }

            string targetChecksum = CanonicalChecksum(found);
            VerifyRecordOutcome outcome;
            if (string.Equals(sourceChecksum, targetChecksum, StringComparison.Ordinal))
            {
                outcome = VerifyRecordOutcome.Matched;
            }
            else
            {
                outcome = VerifyRecordOutcome.ChecksumMismatch;
            }

            return (outcome, targetKey);
        }

        private static void ApplyOutcome(VerifyRecordOutcome outcome, string? targetKey, SourceRecord record, ref int matchedCount, ref int missingFromTargetCount, ref int missingSourceKeyCount, ref int checksumMismatchCount, ref int mappingFailedCount, ref int unverifiableCount, List<string> missingKeys, List<string> missingSourceKeys, List<string> mismatchedKeys)
        {
            if (outcome == VerifyRecordOutcome.Matched)
            {
                matchedCount++;
                return;
            }

            if (outcome == VerifyRecordOutcome.MissingFromTarget)
            {
                missingFromTargetCount++;
                AddSample(missingKeys, targetKey);
                return;
            }

            if (outcome == VerifyRecordOutcome.ChecksumMismatch)
            {
                checksumMismatchCount++;
                AddSample(mismatchedKeys, targetKey);
                return;
            }

            if (outcome == VerifyRecordOutcome.MappingFailed)
            {
                mappingFailedCount++;
                AddSample(missingKeys, record.SourceId);
                return;
            }

            if (outcome == VerifyRecordOutcome.MissingSourceKey)
            {
                missingSourceKeyCount++;
                AddSample(missingSourceKeys, record.SourceId);
                return;
            }

            if (outcome == VerifyRecordOutcome.Unverifiable)
            {
                unverifiableCount++;
            }
        }

        private static void AddSample(List<string> sample, string? value)
        {
            if (value != null && sample.Count < 20)
            {
                sample.Add(value);
            }
        }

        private static void ValidateCapabilities(MigrationPlan plan, ISourceAdapter source, ITargetAdapter target)
        {
            if (!source.Capabilities.CanRead)
            {
                throw new InvalidOperationException("Source adapter '" + source.Name + "' cannot read.");
            }

            if (!target.Capabilities.CanWrite)
            {
                throw new InvalidOperationException("Target adapter '" + target.Name + "' cannot write.");
            }

            if (plan.ApplyMode == ApplyMode.Upsert && !target.Capabilities.CanUpsert)
            {
                throw new InvalidOperationException("Target adapter '" + target.Name + "' does not support upsert.");
            }
        }


        private static async Task ProcessStreamAsync(RecordProcessContext context, RunState state, CancellationToken cancellationToken)
        {
            bool blocked = state.InitialBlocked;
            int rowIndex = 0;
            await foreach (SourceRecord record in context.Source.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                cancellationToken.ThrowIfCancellationRequested();
                ValidateStreamRecord(record, rowIndex, state, context);
                if (state.Committed.Contains(record.SourceId))
                {
                    blocked = await HandleCommittedAsync(record, rowIndex, state, context, blocked, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    blocked = await HandleNewRecordAsync(record, rowIndex, state, context, blocked, cancellationToken).ConfigureAwait(false);
                }

                rowIndex++;
                ReportProgress(context, rowIndex, state.Total);
            }

            if (rowIndex != state.Total)
            {
                throw new InvalidOperationException("Source changed during the run: records are missing.");
            }
        }

        private static void ValidateStreamRecord(SourceRecord record, int rowIndex, RunState state, RecordProcessContext context)
        {
            if (record == null)
            {
                throw new InvalidOperationException("Source adapter returned a null record.");
            }

            if (rowIndex >= state.Total)
            {
                throw new InvalidOperationException("Source changed during the run: extra records appeared.");
            }

            if (!string.Equals(record.SourceId, context.SourceIndex.SourceIds[rowIndex], StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Source changed during the run: record order or identity changed.");
            }
        }

        private static async Task<bool> HandleCommittedAsync(SourceRecord record, int rowIndex, RunState state, RecordProcessContext context, bool blocked, CancellationToken cancellationToken)
        {
            if (!state.ResultIndex.TryGetValue(record.SourceId, out int existingIndex))
            {
                return blocked;
            }

            RowResult existing = state.Results[existingIndex];
            if (existing.Outcome != RowOutcome.Unresolved)
            {
                return blocked;
            }

            RowResult reconciled;
            if (!blocked && string.IsNullOrWhiteSpace(existing.TargetKey))
            {
                reconciled = await ProcessRecordAsync(record, rowIndex, context, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                reconciled = await ReconcileUnresolvedAsync(record, existing, context, cancellationToken).ConfigureAwait(false);
            }
            if (reconciled.Outcome != existing.Outcome)
            {
                // Replace the row in place so the result index stays valid without
                // rebuilding it; the dirty index is checkpointed on the next save.
                state.Results[existingIndex] = reconciled;
                state.DirtyIndices.Add(existingIndex);
            }

            await SaveCheckpointIfNeededAsync(context.CheckpointStore, state, context.Plan.BatchSize, record.SourceId, reconciled.Outcome, cancellationToken).ConfigureAwait(false);
            return reconciled.Outcome == RowOutcome.Unresolved;
        }

        private static async Task<bool> HandleNewRecordAsync(SourceRecord record, int rowIndex, RunState state, RecordProcessContext context, bool blocked, CancellationToken cancellationToken)
        {
            RowResult rowResult;
            if (IsQuarantined(record.SourceId, context))
            {
                rowResult = BuildQuarantinedResult(record.SourceId);
            }
            else if (blocked)
            {
                rowResult = new RowResult(record.SourceId, null, RowOutcome.Unresolved, "blocked-by-unresolved", "Stopped because a previous write outcome is unresolved.", null);
            }
            else
            {
                rowResult = await ProcessRecordAsync(record, rowIndex, context, cancellationToken).ConfigureAwait(false);
            }

            if (state.ResultIndex.TryGetValue(rowResult.SourceId, out int existingIndex))
            {
                state.Results[existingIndex] = rowResult;
                if (existingIndex < state.SavedCount)
                {
                    state.DirtyIndices.Add(existingIndex);
                }
            }
            else
            {
                state.ResultIndex[rowResult.SourceId] = state.Results.Count;
                state.Results.Add(rowResult);
            }

            if (rowResult.Outcome != RowOutcome.Failed)
            {
                state.Committed.Add(record.SourceId);
            }

            await SaveCheckpointIfNeededAsync(context.CheckpointStore, state, context.Plan.BatchSize, record.SourceId, rowResult.Outcome, cancellationToken).ConfigureAwait(false);
            if (rowResult.Outcome == RowOutcome.Unresolved)
            {
                return true;
            }

            return blocked;
        }

        private static void ReportProgress(RecordProcessContext context, int rowIndex, int total)
        {
            if (context.Progress != null)
            {
                context.Progress.Report(new MigrationProgress { Processed = rowIndex, Total = total });
            }
        }

        private static async Task SaveCheckpointIfNeededAsync(ICheckpointStore checkpointStore, RunState state, int batchSize, string sourceId, RowOutcome outcome, CancellationToken cancellationToken)
        {
            if (!ShouldSaveCheckpoint(state, batchSize, outcome))
            {
                return;
            }

            List<RowResult> delta = BuildCheckpointDelta(state);
            if (delta.Count == 0)
            {
                return;
            }

            await checkpointStore.AppendAsync(new MigrationCheckpoint(state.PlanHash, state.SourceFingerprint, sourceId, delta), cancellationToken).ConfigureAwait(false);
            state.SavedCount = state.Results.Count;
            state.DirtyIndices.Clear();
        }

        private static bool ShouldSaveCheckpoint(RunState state, int batchSize, RowOutcome outcome)
        {
            if (!(state.Results.Count % batchSize == 0 || outcome == RowOutcome.Unresolved || outcome == RowOutcome.Failed))
            {
                return false;
            }

            if (state.Results.Count <= state.SavedCount && state.DirtyIndices.Count == 0)
            {
                return false;
            }

            return true;
        }

        private static List<RowResult> BuildCheckpointDelta(RunState state)
        {
            List<RowResult> delta = new List<RowResult>();
            foreach (int dirty in state.DirtyIndices)
            {
                if (dirty >= 0 && dirty < state.Results.Count && dirty < state.SavedCount)
                {
                    delta.Add(state.Results[dirty]);
                }
            }

            for (int i = state.SavedCount; i < state.Results.Count; i++)
            {
                delta.Add(state.Results[i]);
            }

            return delta;
        }

        private sealed class SourceIndex
        {
            public SourceIndex(List<string> sourceIds, List<string?> keys, Dictionary<string, List<int>> keyIndex, Dictionary<string, List<int>> blockIndex, List<DuplicateGroup> duplicates)
            {
                SourceIds = sourceIds;
                Keys = keys;
                KeyIndex = keyIndex;
                BlockIndex = blockIndex;
                Duplicates = duplicates;
            }

            public Dictionary<string, List<int>> BlockIndex { get; }
            public List<DuplicateGroup> Duplicates { get; }
            public Dictionary<string, List<int>> KeyIndex { get; }
            public List<string?> Keys { get; }
            public int Count { get { return SourceIds.Count; } }
            public List<string> SourceIds { get; }
        }

        private static async Task<SourceIndex> BuildSourceIndexAsync(ISourceAdapter source, MigrationPlan plan, QualityGateStream? gateStream, CancellationToken cancellationToken)
        {
            List<string> sourceIds = new List<string>();
            List<string?> keys = new List<string?>();
            Dictionary<string, List<int>> keyIndex = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            HashSet<string> idSet = new HashSet<string>(StringComparer.Ordinal);
            int rowIndex = 0;
            await foreach (SourceRecord record in source.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (record == null)
                {
                    throw new InvalidOperationException("Source adapter returned a null record.");
                }

                if (!idSet.Add(record.SourceId))
                {
                    throw new InvalidOperationException("Source contains duplicate stable source id '" + record.SourceId + "'.");
                }

                RecordGate(gateStream, record);
                string? key = TryReadString(record.Data, plan.SourceKeyField);
                sourceIds.Add(record.SourceId);
                keys.Add(key);
                if (!string.IsNullOrWhiteSpace(key))
                {
                    List<int>? list;
                    if (!keyIndex.TryGetValue(key, out list))
                    {
                        list = new List<int>();
                        keyIndex[key] = list;
                    }

                    list.Add(rowIndex);
                }

                rowIndex++;
            }

            Dictionary<string, List<int>> blockIndex = BuildBlockIndex(keyIndex);
            List<IReadOnlyDictionary<string, string?>> duplicateRows = new List<IReadOnlyDictionary<string, string?>>(rowIndex);
            for (int i = 0; i < rowIndex; i++)
            {
                Dictionary<string, string?> row = new Dictionary<string, string?>(StringComparer.Ordinal);
                row[plan.SourceKeyField] = keys[i];
                duplicateRows.Add(row);
            }

            List<DuplicateGroup> duplicates = DataQualityEngine.FindDuplicates(duplicateRows, new string[] { plan.SourceKeyField }).Groups.ToList();
            return new SourceIndex(sourceIds, keys, keyIndex, blockIndex, duplicates);
        }

        private static void RecordGate(QualityGateStream? gateStream, SourceRecord record)
        {
            if (gateStream == null) { return; }
            gateStream.Add(record);
        }

        private static Dictionary<string, List<int>> BuildBlockIndex(Dictionary<string, List<int>> keyIndex)
        {
            Dictionary<string, List<int>> blockIndex = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, List<int>> entry in keyIndex)
            {
                string block = BlockingKey(entry.Key);
                List<int>? list;
                if (!blockIndex.TryGetValue(block, out list))
                {
                    list = new List<int>();
                    blockIndex[block] = list;
                }

                list.AddRange(entry.Value);
            }

            return blockIndex;
        }

        private static bool IsQuarantined(string sourceId, RecordProcessContext context)
        {
            return context.QuarantineAll || context.QuarantineSourceIds.Contains(sourceId);
        }

        private static RowResult BuildQuarantinedResult(string sourceId)
        {
            return new RowResult(sourceId, null, RowOutcome.Quarantined, "quality-gate-quarantine", "Row was quarantined by a quality gate.", Evidence("action", "Quarantine"));
        }

        private static void RecordPostLoadGate(RecordProcessContext context, SourceRecord record, MapResult mapped, RowResult applied)
        {
            if (context.PostLoadGateStream == null)
            {
                return;
            }

            if (applied.Outcome != RowOutcome.Written && applied.Outcome != RowOutcome.Skipped)
            {
                return;
            }

            if (mapped.Target == null)
            {
                return;
            }

            context.PostLoadGateStream.Add(new SourceRecord(record.SourceId, mapped.Target));
        }

        private static async Task<RowResult> ProcessRecordAsync(SourceRecord record, int rowIndex, RecordProcessContext context, CancellationToken cancellationToken)
        {
            string? sourceKey = TryReadString(record.Data, context.Plan.SourceKeyField);
            if (string.IsNullOrWhiteSpace(sourceKey))
            {
                return new RowResult(record.SourceId, null, RowOutcome.Failed, "missing-source-key", "Source key is missing or blank.", Evidence("sourceKeyField", context.Plan.SourceKeyField));
            }

            RowResult? duplicateResult = EvaluateDuplicate(record, rowIndex, context.Plan, context.KeyIndex);
            if (duplicateResult != null) { return duplicateResult; }

            RowResult? ambiguityResult = EvaluateAmbiguity(record, rowIndex, context.Plan, context.SourceIndex);
            if (ambiguityResult != null) { return ambiguityResult; }

            MapResult mapped = RecordMapper.Map(context.DataMap, record.Data);
            if (!mapped.Success || mapped.Target == null)
            {
                return new RowResult(record.SourceId, sourceKey, RowOutcome.Failed, "mapping-error", "Mapping failed.", MapErrorsEvidence(mapped.Errors));
            }

            string? targetKey = TryReadString(mapped.Target, context.Plan.TargetKeyField);
            if (string.IsNullOrWhiteSpace(targetKey))
            {
                targetKey = sourceKey;
                mapped.Target[context.Plan.TargetKeyField] = sourceKey;
            }

            List<string> typeErrors = ValidateTypes(mapped.Target, context.Plan.TargetSchema);
            if (typeErrors.Count > 0)
            {
                return new RowResult(record.SourceId, targetKey, RowOutcome.Failed, "type-error", "Target type validation failed.", ErrorListEvidence(typeErrors));
            }

            if (context.Options.DryRun)
            {
                return new RowResult(record.SourceId, targetKey, RowOutcome.Skipped, "dry-run", "Dry run performed zero target writes.", null);
            }

            RowResult applied = await ApplyAsync(record.SourceId, targetKey, mapped.Target, context.Plan, context.Target, cancellationToken).ConfigureAwait(false);
            RecordPostLoadGate(context, record, mapped, applied);

            return applied;
        }

        private static RunState CreateState(SourceIndex sourceIndex, MigrationCheckpoint? checkpoint, string planHash, string sourceFingerprint)
        {
            List<RowResult> results = new List<RowResult>();
            Dictionary<string, int> resultIndex = new Dictionary<string, int>(StringComparer.Ordinal);
            HashSet<string> committed = new HashSet<string>(StringComparer.Ordinal);
            bool initialBlocked = false;
            if (checkpoint != null)
            {
                for (int i = 0; i < checkpoint.Rows.Count; i++)
                {
                    RowResult row = checkpoint.Rows[i];
                    resultIndex[row.SourceId] = results.Count;
                    results.Add(row);
                    if (row.Outcome != RowOutcome.Failed)
                    {
                        committed.Add(row.SourceId);
                    }

                    if (row.Outcome == RowOutcome.Unresolved)
                    {
                        initialBlocked = true;
                    }
                }
            }

            int savedCount = results.Count;
            return new RunState(sourceIndex.Count, committed, results, resultIndex, planHash, sourceFingerprint, initialBlocked, savedCount, new HashSet<int>());
        }

        private static RowResult? EvaluateDuplicate(SourceRecord record, int rowIndex, MigrationPlan plan, Dictionary<string, List<int>> keyIndex)
        {
            string? sourceKey = TryReadString(record.Data, plan.SourceKeyField);
            if (string.IsNullOrWhiteSpace(sourceKey))
            {
                return null;
            }

            if (!keyIndex.TryGetValue(sourceKey, out List<int>? indexes) || indexes.Count < 2)
            {
                return null;
            }

            if (plan.DuplicatePolicy == DuplicatePolicy.Error)
            {
                return new RowResult(record.SourceId, sourceKey, RowOutcome.Failed, "duplicate-key", "Duplicate source key.", Evidence("key", sourceKey));
            }

            if (plan.DuplicatePolicy == DuplicatePolicy.Quarantine)
            {
                return new RowResult(record.SourceId, sourceKey, RowOutcome.Quarantined, "duplicate-key", "Duplicate source key quarantined.", Evidence("key", sourceKey));
            }

            int first = indexes[0];
            if (first != rowIndex)
            {
                return new RowResult(record.SourceId, sourceKey, RowOutcome.Quarantined, "duplicate-key-not-first", "Duplicate source key was not the first record in stable order.", Evidence("key", sourceKey));
            }

            return null;
        }

        private static RowResult? EvaluateAmbiguity(SourceRecord record, int rowIndex, MigrationPlan plan, SourceIndex sourceIndex)
        {
            string? sourceKey = TryReadString(record.Data, plan.SourceKeyField);
            if (string.IsNullOrWhiteSpace(sourceKey)) { return null; }
            List<SourceRecord> candidates = CollectBlockedCandidates(rowIndex, sourceIndex, sourceKey, plan);
            if (candidates.Count == 0) { return null; }
            MatchScorer<SourceRecord> scorer = new MatchScorer<SourceRecord>(new MatchField<SourceRecord>[] { new MatchField<SourceRecord>(plan.SourceKeyField, 1.0d, r => TryReadString(r.Data, plan.SourceKeyField)) }, r => r.SourceId, 0.92d, 0.03d, true);
            MatchResult<SourceRecord> match = scorer.Rank(record, candidates);
            return match.IsAmbiguous ? new RowResult(record.SourceId, sourceKey, RowOutcome.Ambiguous, "ambiguous-match", "Potential fuzzy duplicate requires review.", Evidence("key", sourceKey)) : null;
        }

        private static List<SourceRecord> CollectBlockedCandidates(int rowIndex, SourceIndex sourceIndex, string sourceKey, MigrationPlan plan)
        {
            string block = BlockingKey(sourceKey);
            List<SourceRecord> candidates = new List<SourceRecord>();
            if (!sourceIndex.BlockIndex.TryGetValue(block, out List<int>? indexes))
            {
                return candidates;
            }

            for (int c = 0; c < indexes.Count && candidates.Count < 25; c++)
            {
                int idx = indexes[c];
                if (idx == rowIndex) { continue; }
                string candidateId = sourceIndex.SourceIds[idx];
                string? candidateKey = sourceIndex.Keys[idx];
                JsonObject data = new JsonObject();
                if (!string.IsNullOrWhiteSpace(candidateKey))
                {
                    data[plan.SourceKeyField] = candidateKey;
                }

                candidates.Add(new SourceRecord(candidateId, data));
            }

            return candidates;
        }

        private static string BlockingKey(string value)
        {
            string normalized = value.Trim().ToUpperInvariant();
            if (normalized.Length > 6)
            {
                return normalized.Substring(0, 6);
            }

            return normalized;
        }

        private static string CanonicalChecksum(JsonObject row)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(CanonicalJson(row))));
        }

        private static string CanonicalJson(JsonNode node)
        {
            StringBuilder sb = new StringBuilder();
            AppendCanonical(sb, node);
            return sb.ToString();
        }

        private static void AppendCanonical(StringBuilder sb, JsonNode? node)
        {
            if (node == null)
            {
                sb.Append("null");
                return;
            }

            switch (node)
            {
                case JsonObject obj:
                    sb.Append('{');
                    bool first = true;
                    foreach (KeyValuePair<string, JsonNode?> property in obj.OrderBy(p => p.Key, StringComparer.Ordinal))
                    {
                        if (!first)
                        {
                            sb.Append(',');
                        }

                        first = false;
                        sb.Append(JsonSerializer.Serialize(property.Key));
                        sb.Append(':');
                        AppendCanonical(sb, property.Value);
                    }

                    sb.Append('}');
                    break;
                case JsonArray array:
                    sb.Append('[');
                    for (int i = 0; i < array.Count; i++)
                    {
                        if (i > 0)
                        {
                            sb.Append(',');
                        }

                        AppendCanonical(sb, array[i]);
                    }

                    sb.Append(']');
                    break;
                default:
                    sb.Append(node.ToJsonString());
                    break;
            }
        }

        private static async Task<RowResult> ReconcileUnresolvedAsync(SourceRecord record, RowResult existing, RecordProcessContext context, CancellationToken cancellationToken)
        {
            if (!context.Target.Capabilities.CanReadBack || string.IsNullOrWhiteSpace(existing.TargetKey))
            {
                return existing;
            }

            string? sourceKey = TryReadString(record.Data, context.Plan.SourceKeyField);
            if (string.IsNullOrWhiteSpace(sourceKey))
            {
                return existing;
            }

            MapResult mapped = RecordMapper.Map(context.DataMap, record.Data);
            if (!mapped.Success || mapped.Target == null)
            {
                return existing;
            }

            JsonObject? found = await context.Target.FindByKeyAsync(existing.TargetKey, cancellationToken).ConfigureAwait(false);
            if (found != null && JsonNode.DeepEquals(found, mapped.Target))
            {
                if (context.PostLoadGateStream != null)
                {
                    context.PostLoadGateStream.Add(new SourceRecord(record.SourceId, found));
                }
                return new RowResult(record.SourceId, existing.TargetKey, RowOutcome.Written, "reconciled-after-unknown", "Write outcome was unknown but readback confirmed the expected row.", null);
            }

            return existing;
        }

        private static async Task<RowResult> ApplyAsync(string sourceId, string targetKey, JsonObject row, MigrationPlan plan, ITargetAdapter target, CancellationToken cancellationToken)
        {
            if (target.Capabilities.CanReadBack)
            {
                JsonObject? existing = await target.FindByKeyAsync(targetKey, cancellationToken).ConfigureAwait(false);
                RowResult? existingResult = EvaluateExistingRow(existing, sourceId, targetKey, row, plan);
                if (existingResult != null)
                {
                    return existingResult;
                }
            }

            WriteReceipt receipt = await target.WriteAsync(targetKey, row, plan.ApplyMode, cancellationToken).ConfigureAwait(false);
            return await EvaluateWriteReceiptAsync(receipt, sourceId, targetKey, row, target, cancellationToken).ConfigureAwait(false);
        }

        private static RowResult? EvaluateExistingRow(JsonObject? existing, string sourceId, string targetKey, JsonObject row, MigrationPlan plan)
        {
            if (existing == null)
            {
                return null;
            }

            if (JsonNode.DeepEquals(existing, row))
            {
                return new RowResult(sourceId, targetKey, RowOutcome.Skipped, "already-applied", "Target already contains an equivalent row for the key.", null);
            }

            if (plan.ApplyMode == ApplyMode.Insert)
            {
                return new RowResult(sourceId, targetKey, RowOutcome.Failed, "target-key-exists", "Target key already exists and mode is Insert.", Evidence("targetKey", targetKey));
            }

            return null;
        }

        private static async Task<RowResult> EvaluateWriteReceiptAsync(WriteReceipt receipt, string sourceId, string targetKey, JsonObject row, ITargetAdapter target, CancellationToken cancellationToken)
        {
            if (receipt.Status == WriteStatus.Applied)
            {
                return new RowResult(sourceId, targetKey, RowOutcome.Written, "written", receipt.Message, null);
            }

            if (receipt.Status == WriteStatus.AlreadyApplied)
            {
                return new RowResult(sourceId, targetKey, RowOutcome.Skipped, "already-applied", receipt.Message, null);
            }

            if (receipt.Status == WriteStatus.Failed)
            {
                return new RowResult(sourceId, targetKey, RowOutcome.Failed, "target-write-failed", receipt.Message, null);
            }

            if (!target.Capabilities.CanReadBack)
            {
                return new RowResult(sourceId, targetKey, RowOutcome.Unresolved, "unknown-write-outcome", "Target write outcome is unknown; reconcile before retry.", Evidence("targetKey", targetKey));
            }

            JsonObject? after = await target.FindByKeyAsync(targetKey, cancellationToken).ConfigureAwait(false);
            if (after != null && JsonNode.DeepEquals(after, row))
            {
                return new RowResult(sourceId, targetKey, RowOutcome.Written, "reconciled-after-unknown", "Write outcome was unknown but readback confirmed the expected row.", null);
            }

            return new RowResult(sourceId, targetKey, RowOutcome.Unresolved, "unknown-write-outcome", "Target write outcome is unknown; reconcile before retry.", Evidence("targetKey", targetKey));
        }

        private static List<string> ValidateTypes(JsonObject row, IReadOnlyList<FieldSchema> schema)
        {
            List<string> errors = new List<string>();
            for (int i = 0; i < schema.Count; i++)
            {
                ValidateField(schema[i], row, errors);
            }

            return errors;
        }

        private static void ValidateField(FieldSchema field, JsonObject row, List<string> errors)
        {
            JsonNode? value;
            bool has = row.TryGetPropertyValue(field.Name, out value);
            if (!has)
            {
                if (field.Required) { errors.Add(field.Name + ":missing"); }
                return;
            }

            if (value == null)
            {
                if (field.Required) { errors.Add(field.Name + ":null"); }
                return;
            }

            string? error = ValidateValue(field, value);
            if (error != null)
            {
                errors.Add(field.Name + ":" + error);
            }
        }

        private static string? ValidateValue(FieldSchema field, JsonNode value)
        {
            if (field.Type == FieldType.String) { return ValidateString(value); }
            if (field.Type == FieldType.Integer) { return ValidateInteger(value); }
            if (field.Type == FieldType.Boolean) { return ValidateBoolean(value); }
            if (field.Type == FieldType.Decimal) { return ValidateDecimal(field, value); }
            if (field.Type == FieldType.DateTimeUtc) { return ValidateDateTime(value); }
            if (field.Type == FieldType.Binary) { return ValidateBinary(value); }
            if (field.Type == FieldType.Json) { return ValidateJson(value); }
            return "unsupported-type";
        }

        private static string? ValidateBoolean(JsonNode value)
        {
            return value is JsonValue bv && bv.TryGetValue<bool>(out _) ? null : "expected-boolean";
        }

        private static string? ValidateInteger(JsonNode value)
        {
            return value is JsonValue iv && iv.TryGetValue<long>(out _) ? null : "expected-integer";
        }

        private static string? ValidateJson(JsonNode value)
        {
            return (value is JsonObject || value is JsonArray) ? null : "expected-json";
        }

        private static string? ValidateString(JsonNode value)
        {
            return value is JsonValue sv && sv.TryGetValue<string>(out _) ? null : "expected-string";
        }

        private static string? ValidateDecimal(FieldSchema field, JsonNode value)
        {
            if (!(value is JsonValue jv))
            {
                return "expected-decimal";
            }

            decimal number;
            if (jv.TryGetValue<decimal>(out number))
            {
                decimal rounded = decimal.Round(number, field.Scale.GetValueOrDefault(), MidpointRounding.AwayFromZero);
                if (rounded != number)
                {
                    return "decimal-scale";
                }

                return null;
            }

            if (jv.TryGetValue<double>(out _))
            {
                return "decimal-must-not-be-binary-floating-point";
            }

            return "expected-decimal";
        }

        private static string? ValidateDateTime(JsonNode value)
        {
            if (!(value is JsonValue jv) || !jv.TryGetValue<string>(out string? text) || string.IsNullOrWhiteSpace(text))
            {
                return "expected-datetime-utc-string";
            }

            DateTimeOffset parsed;
            if (!DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out parsed))
            {
                return "invalid-datetime";
            }

            if (parsed.Offset != TimeSpan.Zero)
            {
                return "datetime-must-be-utc";
            }

            return null;
        }

        private static string? ValidateBinary(JsonNode value)
        {
            if (!(value is JsonValue jv) || !jv.TryGetValue<string>(out string? text) || text == null)
            {
                return "expected-base64-string";
            }

            Span<byte> buffer = new Span<byte>(new byte[text.Length]);
            return Convert.TryFromBase64String(text, buffer, out int _) ? null : "invalid-base64";
        }

        private static void AssertFingerprint(MigrationRunOptions options, string sourceFingerprint, string planHash)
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
                    throw new InvalidOperationException("An expected source fingerprint is required for apply runs.");
                }

                if (string.IsNullOrWhiteSpace(options.ExpectedPlanHash))
                {
                    throw new InvalidOperationException("An expected plan hash is required for apply runs.");
                }
            }
        }

        private static RunSummary BuildBlockedSummary(MigrationPlan plan, MigrationRunOptions options, string sourceFingerprint, QualityGateReport report)
        {
            IReadOnlyList<QualityGateFinding> findings = report.Findings;
            List<RowResult> rows = new List<RowResult>();
            for (int i = 0; i < findings.Count; i++)
            {
                QualityGateFinding finding = findings[i];
                rows.Add(new RowResult("quality-gate:" + finding.GateName, null, RowOutcome.Failed, finding.ReasonCode, finding.Message, finding.Evidence));
            }

            if (rows.Count == 0)
            {
                rows.Add(new RowResult("quality-gate", null, RowOutcome.Failed, "quality-gate-blocked", "A quality gate blocked the run.", null));
            }

            RunSummarySpec spec = new RunSummarySpec
            {
                PlanName = plan.Name,
                PlanHash = plan.ComputePlanHash(),
                SourceFingerprint = sourceFingerprint,
                Phase = RunPhase.Validate,
                DryRun = options.DryRun,
                Resumed = false,
                Total = rows.Count,
                Failed = rows.Count,
                Rows = rows,
                MaxBufferedSourceRecords = rows.Count,
                QualityGateReport = report
            };
            return new RunSummary(spec);
        }

        private static RunSummary BuildSummary(RunSummaryInput input)
        {
            RunSummarySpec spec = new RunSummarySpec { PlanName = input.PlanName, PlanHash = input.PlanHash, SourceFingerprint = input.SourceFingerprint, Phase = input.Phase, DryRun = input.DryRun, Resumed = input.Resumed, Total = input.Total, Rows = input.Rows, MaxBufferedSourceRecords = input.MaxBufferedSourceRecords, QualityGateReport = input.QualityGateReport };
            for (int i = 0; i < input.Rows.Count; i++) { AddOutcome(spec, input.Rows[i].Outcome); }
            return new RunSummary(spec);
        }

        private static void AddOutcome(RunSummarySpec spec, RowOutcome outcome)
        {
            if (outcome == RowOutcome.Written) { spec.Written++; return; }
            if (outcome == RowOutcome.Skipped) { spec.Skipped++; return; }
            if (outcome == RowOutcome.Quarantined) { spec.Quarantined++; return; }
            if (outcome == RowOutcome.Ambiguous) { spec.Ambiguous++; return; }
            if (outcome == RowOutcome.Unresolved) { spec.Unresolved++; return; }
            spec.Failed++;
        }

        private static JsonObject Evidence(string key, string value)
        {
            JsonObject obj = new JsonObject();
            obj[key] = value;
            return obj;
        }

        private static JsonObject ErrorListEvidence(List<string> errors)
        {
            JsonArray arr = new JsonArray();
            for (int i = 0; i < errors.Count; i++)
            {
                arr.Add(errors[i]);
            }

            JsonObject obj = new JsonObject();
            obj["errors"] = arr;
            return obj;
        }

        private static JsonObject MapErrorsEvidence(IReadOnlyList<MapError> errors)
        {
            JsonArray arr = new JsonArray();
            for (int i = 0; i < errors.Count; i++)
            {
                JsonObject e = new JsonObject();
                e["code"] = errors[i].Code;
                e["sourcePath"] = errors[i].SourcePath;
                e["targetPath"] = errors[i].TargetPath;
                arr.Add(e);
            }

            JsonObject obj = new JsonObject();
            obj["mappingErrors"] = arr;
            return obj;
        }

        private static string? TryReadString(JsonObject obj, string path)
        {
            JsonNode? node = Navigate(obj, path);
            if (node == null)
            {
                return null;
            }

            if (node is JsonValue value)
            {
                if (value.TryGetValue<string>(out string? s))
                {
                    return s;
                }

                if (value.TryGetValue<long>(out long l))
                {
                    return l.ToString(CultureInfo.InvariantCulture);
                }

                if (value.TryGetValue<int>(out int i))
                {
                    return i.ToString(CultureInfo.InvariantCulture);
                }
            }

            return node.ToJsonString();
        }

        private static JsonNode? Navigate(JsonObject obj, string path)
        {
            string[] parts = path.Split('.', StringSplitOptions.RemoveEmptyEntries);
            JsonNode? current = obj;
            for (int i = 0; i < parts.Length; i++)
            {
                if (current is not JsonObject curObj)
                {
                    return null;
                }

                JsonNode? next;
                if (!curObj.TryGetPropertyValue(parts[i], out next))
                {
                    return null;
                }

                current = next;
            }

            return current;
        }
        private sealed class RecordProcessContext
        {
            public RecordProcessContext(MigrationPlan plan, DataMap dataMap, Dictionary<string, List<int>> keyIndex, Dictionary<string, List<int>> blockIndex, List<DuplicateGroup> duplicates, SourceIndex sourceIndex, ITargetAdapter target, MigrationRunOptions options, IProgress<MigrationProgress>? progress, QualityGateStream? postLoadGateStream)
            {
                Plan = plan;
                DataMap = dataMap;
                KeyIndex = keyIndex;
                BlockIndex = blockIndex;
                Duplicates = duplicates;
                SourceIndex = sourceIndex;
                Target = target;
                Options = options;
                Progress = progress;
                PostLoadGateStream = postLoadGateStream;
            }

            public Dictionary<string, List<int>> BlockIndex { get; }
            public DataMap DataMap { get; }
            public List<DuplicateGroup> Duplicates { get; }
            public Dictionary<string, List<int>> KeyIndex { get; }
            public MigrationRunOptions Options { get; }
            public MigrationPlan Plan { get; }
            public IProgress<MigrationProgress>? Progress { get; }
            public QualityGateStream? PostLoadGateStream { get; }
            public ICheckpointStore CheckpointStore { get; set; } = default!;
            public ISourceAdapter Source { get; set; } = default!;
            public SourceIndex SourceIndex { get; }
            public ITargetAdapter Target { get; }
            public bool QuarantineAll { get; set; }
            public HashSet<string> QuarantineSourceIds { get; set; } = new HashSet<string>(StringComparer.Ordinal);
        }

        private sealed class RunState
        {
            public RunState(int total, HashSet<string> committed, List<RowResult> results, Dictionary<string, int> resultIndex, string planHash, string sourceFingerprint, bool initialBlocked, int savedCount, HashSet<int> dirtyIndices)
            {
                Total = total;
                Committed = committed;
                Results = results;
                ResultIndex = resultIndex;
                PlanHash = planHash;
                SourceFingerprint = sourceFingerprint;
                InitialBlocked = initialBlocked;
                SavedCount = savedCount;
                DirtyIndices = dirtyIndices;
            }

            public HashSet<int> DirtyIndices { get; }
            public HashSet<string> Committed { get; }
            public bool InitialBlocked { get; }
            public bool QuarantineAll { get; set; }
            public HashSet<string> QuarantineSourceIds { get; } = new HashSet<string>(StringComparer.Ordinal);
            public string PlanHash { get; }
            public int SavedCount { get; set; }
            public List<RowResult> Results { get; }
            public Dictionary<string, int> ResultIndex { get; }
            public string SourceFingerprint { get; }
            public int Total { get; }
        }

        private sealed class RunSummaryInput
        {
            public RunSummaryInput(string planName, string planHash, string sourceFingerprint, RunPhase phase, bool dryRun, bool resumed, int total, List<RowResult> rows, int maxBufferedSourceRecords)
            {
                PlanName = planName;
                PlanHash = planHash;
                SourceFingerprint = sourceFingerprint;
                Phase = phase;
                DryRun = dryRun;
                Resumed = resumed;
                Total = total;
                Rows = rows;
                MaxBufferedSourceRecords = maxBufferedSourceRecords;
            }

            public bool DryRun { get; }
            public RunPhase Phase { get; }
            public string PlanHash { get; }
            public string PlanName { get; }
            public bool Resumed { get; }
            public int MaxBufferedSourceRecords { get; }
            public List<RowResult> Rows { get; }
            public string SourceFingerprint { get; }
            public int Total { get; }
            public QualityGateReport? QualityGateReport { get; set; }
        }

        private sealed class VerificationCounts
        {
            public int Missing { get; set; }
            public int Verified { get; set; }
            public int Written { get; set; }
        }
    }

    /// <summary>Discovery report for CLI/GUI.</summary>
    public sealed class DiscoveryReport
    {
        /// <summary>Creates report.</summary>
        public DiscoveryReport(string sourceName, ProviderCapabilities sourceCapabilities, DataSchema sourceSchema, string targetName, ProviderCapabilities targetCapabilities, DataSchema targetSchema, string sourceFingerprint)
        {
            SourceName = sourceName ?? throw new ArgumentNullException(nameof(sourceName));
            SourceCapabilities = sourceCapabilities ?? throw new ArgumentNullException(nameof(sourceCapabilities));
            SourceSchema = sourceSchema ?? throw new ArgumentNullException(nameof(sourceSchema));
            TargetName = targetName ?? throw new ArgumentNullException(nameof(targetName));
            TargetCapabilities = targetCapabilities ?? throw new ArgumentNullException(nameof(targetCapabilities));
            TargetSchema = targetSchema ?? throw new ArgumentNullException(nameof(targetSchema));
            SourceFingerprint = sourceFingerprint ?? throw new ArgumentNullException(nameof(sourceFingerprint));
        }

        /// <summary>Gets source capabilities.</summary>
        public ProviderCapabilities SourceCapabilities { get; }
        /// <summary>Gets source fingerprint.</summary>
        public string SourceFingerprint { get; }
        /// <summary>Gets source name.</summary>
        public string SourceName { get; }
        /// <summary>Gets source schema.</summary>
        public DataSchema SourceSchema { get; }
        /// <summary>Gets target capabilities.</summary>
        public ProviderCapabilities TargetCapabilities { get; }
        /// <summary>Gets target name.</summary>
        public string TargetName { get; }
        /// <summary>Gets target schema.</summary>
        public DataSchema TargetSchema { get; }
    }

    /// <summary>Progress report for a migration run.</summary>
    public sealed class MigrationProgress
    {
        /// <summary>Gets or sets processed row count.</summary>
        public int Processed { get; set; }
        /// <summary>Gets or sets total row count.</summary>
        public int Total { get; set; }
    }

    /// <summary>Verification report.</summary>
    public sealed class VerificationReport
    {
        /// <summary>Creates report.</summary>
        public VerificationReport(int writtenCount, int verifiedPresentCount, int missingCount, IReadOnlyList<string> missingKeysSample, bool readBackSupported)
        {
            if (missingKeysSample == null) { throw new ArgumentNullException(nameof(missingKeysSample)); }
            WrittenCount = writtenCount;
            VerifiedPresentCount = verifiedPresentCount;
            MissingCount = missingCount;
            MissingKeysSample = missingKeysSample;
            ReadBackSupported = readBackSupported;
        }

        /// <summary>Gets missing count.</summary>
        public int MissingCount { get; }
        /// <summary>Gets missing key sample.</summary>
        public IReadOnlyList<string> MissingKeysSample { get; }
        /// <summary>Gets whether readback was supported.</summary>
        public bool ReadBackSupported { get; }
        /// <summary>Gets verified present count.</summary>
        public int VerifiedPresentCount { get; }
        /// <summary>Gets written count.</summary>
        public int WrittenCount { get; }
    }

    /// <summary>Verification of source/target key sets and record content using readback and canonical checksums.</summary>
    public sealed class KeySetVerificationReport
    {
        /// <summary>Creates a report.</summary>
        public KeySetVerificationReport(int sourceRecordCount, int matchedCount, int missingFromTargetCount, int missingSourceKeyCount, int checksumMismatchCount, int mappingFailedCount, bool readBackSupported, int unverifiableCount, IReadOnlyList<string> missingKeysSample, IReadOnlyList<string> missingSourceKeysSample, IReadOnlyList<string> mismatchedKeysSample)
        {
            if (missingKeysSample == null) { throw new ArgumentNullException(nameof(missingKeysSample)); }
            if (missingSourceKeysSample == null) { throw new ArgumentNullException(nameof(missingSourceKeysSample)); }
            if (mismatchedKeysSample == null) { throw new ArgumentNullException(nameof(mismatchedKeysSample)); }
            SourceRecordCount = sourceRecordCount;
            MatchedCount = matchedCount;
            MissingFromTargetCount = missingFromTargetCount;
            MissingSourceKeyCount = missingSourceKeyCount;
            ChecksumMismatchCount = checksumMismatchCount;
            MappingFailedCount = mappingFailedCount;
            ReadBackSupported = readBackSupported;
            MissingKeysSample = missingKeysSample;
            MissingSourceKeysSample = missingSourceKeysSample;
            MismatchedKeysSample = mismatchedKeysSample;
            UnverifiableCount = unverifiableCount;
            KeySetsMatch = MissingFromTargetCount == 0 && missingSourceKeyCount == 0 && mappingFailedCount == 0 && unverifiableCount == 0;
            ContentMatches = MatchedCount == SourceRecordCount;
        }

        /// <summary>Gets checksum mismatch count.</summary>
        public int ChecksumMismatchCount { get; }
        /// <summary>Gets whether every source record's content matched its target readback.</summary>
        public bool ContentMatches { get; }
        /// <summary>Gets whether every source record was mapped and its key is present in the target.</summary>
        public bool KeySetsMatch { get; }
        /// <summary>Gets matched count.</summary>
        public int MatchedCount { get; }
        /// <summary>Gets mapping failed count.</summary>
        public int MappingFailedCount { get; }
        /// <summary>Gets missing key sample.</summary>
        public IReadOnlyList<string> MissingKeysSample { get; }
        /// <summary>Gets missing from target count.</summary>
        public int MissingFromTargetCount { get; }
        /// <summary>Gets source records that have no source key and therefore cannot be matched to a target key.</summary>
        public int MissingSourceKeyCount { get; }
        /// <summary>Gets source ids of records that have no source key (capped at 20).</summary>
        public IReadOnlyList<string> MissingSourceKeysSample { get; }
        /// <summary>Gets whether readback was supported.</summary>
        public bool ReadBackSupported { get; }
        /// <summary>Gets source record count.</summary>
        public int SourceRecordCount { get; }
        /// <summary>Gets source records that could not be verified because the target does not support readback.</summary>
        public int UnverifiableCount { get; }
        /// <summary>Gets mismatched key sample.</summary>
        public IReadOnlyList<string> MismatchedKeysSample { get; }
    }
}
