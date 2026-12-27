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
        public MigrationRunOptions(bool dryRun, bool allowResume, string? expectedSourceFingerprint)
        {
            DryRun = dryRun;
            AllowResume = allowResume;
            ExpectedSourceFingerprint = expectedSourceFingerprint;
        }

        /// <summary>Gets whether resume from checkpoint is allowed.</summary>
        public bool AllowResume { get; }
        /// <summary>Gets whether target writes are forbidden.</summary>
        public bool DryRun { get; }
        /// <summary>Gets expected source fingerprint for revalidation.</summary>
        public string? ExpectedSourceFingerprint { get; }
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
        public async Task<RunSummary> RunAsync(MigrationPlan plan, ISourceAdapter source, ITargetAdapter target, MigrationRunOptions options, CancellationToken cancellationToken)
        {
            ValidateRunArgs(plan, source, target, options);
            string planHash = plan.ComputePlanHash();
            string sourceFingerprint = await source.GetFingerprintAsync(cancellationToken).ConfigureAwait(false);
            AssertFingerprint(options, sourceFingerprint);
            MigrationCheckpoint? checkpoint = options.AllowResume ? await checkpointStore.LoadAsync(planHash, sourceFingerprint, cancellationToken).ConfigureAwait(false) : null;
            List<SourceRecord> sourceRecords = await ReadAllAsync(source, cancellationToken).ConfigureAwait(false);
            ValidateSourceIdentity(sourceRecords);
            RunState state = CreateState(sourceRecords, checkpoint, planHash, sourceFingerprint);
            RecordProcessContext context = new RecordProcessContext(plan, DataMap.Create(plan.Mappings), BuildKeyIndex(sourceRecords, plan), FindDuplicateGroups(sourceRecords, plan), sourceRecords, target, options);
            await ProcessRangeAsync(context, state, cancellationToken).ConfigureAwait(false);
            await SaveFinalCheckpointAsync(state, cancellationToken).ConfigureAwait(false);
            RunPhase phase = options.DryRun ? RunPhase.DryRun : RunPhase.Apply;
            return BuildSummary(new RunSummaryInput(plan.Name, planHash, sourceFingerprint, phase, options.DryRun, checkpoint != null, sourceRecords.Count, state.Results));
        }

        private static async Task<List<SourceRecord>> ReadAllAsync(ISourceAdapter source, CancellationToken cancellationToken)
        {
            List<SourceRecord> records = new List<SourceRecord>();
            await foreach (SourceRecord record in source.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (record == null)
                {
                    throw new InvalidOperationException("Source adapter returned a null record.");
                }

                records.Add(record);
            }

            return records;
        }

        private static void ValidateSourceIdentity(List<SourceRecord> records)
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < records.Count; i++)
            {
                string id = records[i].SourceId;
                if (!ids.Add(id))
                {
                    throw new InvalidOperationException("Source contains duplicate stable source id '" + id + "'.");
                }
            }
        }

        private async Task SaveFinalCheckpointAsync(RunState state, CancellationToken cancellationToken)
        {
            if (state.Results.Count == 0) { return; }
            RowResult last = state.Results[state.Results.Count - 1];
            await checkpointStore.SaveAsync(new MigrationCheckpoint(state.PlanHash, state.SourceFingerprint, last.SourceId, state.Results), cancellationToken).ConfigureAwait(false);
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

        private static Dictionary<string, List<int>> BuildKeyIndex(List<SourceRecord> records, MigrationPlan plan)
        {
            Dictionary<string, List<int>> index = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            for (int i = 0; i < records.Count; i++)
            {
                string? key = TryReadString(records[i].Data, plan.SourceKeyField);
                if (string.IsNullOrWhiteSpace(key))
                {
                    continue;
                }

                List<int>? list;
                if (!index.TryGetValue(key, out list))
                {
                    list = new List<int>();
                    index[key] = list;
                }

                list.Add(i);
            }

            return index;
        }

        private static List<DuplicateGroup> FindDuplicateGroups(List<SourceRecord> records, MigrationPlan plan)
        {
            List<IReadOnlyDictionary<string, string?>> rows = new List<IReadOnlyDictionary<string, string?>>(records.Count);
            for (int i = 0; i < records.Count; i++)
            {
                Dictionary<string, string?> row = new Dictionary<string, string?>(StringComparer.Ordinal);
                row[plan.SourceKeyField] = TryReadString(records[i].Data, plan.SourceKeyField);
                rows.Add(row);
            }

            return DataQualityEngine.FindDuplicates(rows, new string[] { plan.SourceKeyField }).Groups.ToList();
        }

        private async Task ProcessRangeAsync(RecordProcessContext context, RunState state, CancellationToken cancellationToken)
        {
            bool blocked = false;
            for (int i = state.StartIndex; i < state.SourceRecords.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                SourceRecord record = state.SourceRecords[i];
                if (state.Committed.Contains(record.SourceId)) { continue; }
                RowResult rowResult = blocked
                    ? new RowResult(record.SourceId, null, RowOutcome.Unresolved, "blocked-by-unresolved", "Stopped because a previous write outcome is unresolved.", null)
                    : await ProcessRecordAsync(record, i, context, cancellationToken).ConfigureAwait(false);
                state.Results.Add(rowResult);
                if (rowResult.Outcome != RowOutcome.Failed)
                {
                    state.Committed.Add(record.SourceId);
                }
                await SaveCheckpointIfNeededAsync(state, context.Plan.BatchSize, record.SourceId, rowResult.Outcome, cancellationToken).ConfigureAwait(false);
                if (rowResult.Outcome == RowOutcome.Unresolved) { blocked = true; }
            }
        }

        private async Task SaveCheckpointIfNeededAsync(RunState state, int batchSize, string sourceId, RowOutcome outcome, CancellationToken cancellationToken)
        {
            if (state.Results.Count % batchSize == 0 || outcome == RowOutcome.Unresolved || outcome == RowOutcome.Failed)
            {
                await checkpointStore.SaveAsync(new MigrationCheckpoint(state.PlanHash, state.SourceFingerprint, sourceId, state.Results), cancellationToken).ConfigureAwait(false);
            }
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

            RowResult? ambiguityResult = EvaluateAmbiguity(record, rowIndex, context.Plan, context.AllRecords, context.KeyIndex);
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

            return await ApplyAsync(record.SourceId, targetKey, mapped.Target, context.Plan, context.Target, cancellationToken).ConfigureAwait(false);
        }

        private static RunState CreateState(List<SourceRecord> sourceRecords, MigrationCheckpoint? checkpoint, string planHash, string sourceFingerprint)
        {
            List<RowResult> results = new List<RowResult>();
            HashSet<string> committed = new HashSet<string>(StringComparer.Ordinal);
            if (checkpoint != null)
            {
                for (int i = 0; i < checkpoint.Rows.Count; i++)
                {
                    RowResult row = checkpoint.Rows[i];
                    if (row.Outcome == RowOutcome.Failed || row.Outcome == RowOutcome.Unresolved)
                    {
                        continue;
                    }

                    results.Add(row);
                    committed.Add(row.SourceId);
                }
            }

            return new RunState(sourceRecords, 0, committed, results, planHash, sourceFingerprint);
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

        private static RowResult? EvaluateAmbiguity(SourceRecord record, int rowIndex, MigrationPlan plan, List<SourceRecord> allRecords, Dictionary<string, List<int>> keyIndex)
        {
            string? sourceKey = TryReadString(record.Data, plan.SourceKeyField);
            if (string.IsNullOrWhiteSpace(sourceKey)) { return null; }
            List<SourceRecord> candidates = CollectBlockedCandidates(rowIndex, allRecords, keyIndex, sourceKey);
            if (candidates.Count == 0) { return null; }
            MatchScorer<SourceRecord> scorer = new MatchScorer<SourceRecord>(new MatchField<SourceRecord>[] { new MatchField<SourceRecord>(plan.SourceKeyField, 1.0d, r => TryReadString(r.Data, plan.SourceKeyField)) }, r => r.SourceId, 0.92d, 0.03d, true);
            MatchResult<SourceRecord> match = scorer.Rank(record, candidates);
            return match.IsAmbiguous ? new RowResult(record.SourceId, sourceKey, RowOutcome.Ambiguous, "ambiguous-match", "Potential fuzzy duplicate requires review.", Evidence("key", sourceKey)) : null;
        }

        private static List<SourceRecord> CollectBlockedCandidates(int rowIndex, List<SourceRecord> allRecords, Dictionary<string, List<int>> keyIndex, string sourceKey)
        {
            string block = BlockingKey(sourceKey);
            List<SourceRecord> candidates = new List<SourceRecord>();
            foreach (KeyValuePair<string, List<int>> entry in keyIndex)
            {
                if (!string.Equals(BlockingKey(entry.Key), block, StringComparison.Ordinal)) { continue; }
                AddCandidates(entry.Value, rowIndex, allRecords, candidates);
                if (candidates.Count >= 25) { break; }
            }

            return candidates;
        }

        private static void AddCandidates(List<int> indexes, int rowIndex, List<SourceRecord> allRecords, List<SourceRecord> candidates)
        {
            for (int c = 0; c < indexes.Count && candidates.Count < 25; c++)
            {
                int idx = indexes[c];
                if (idx != rowIndex) { candidates.Add(allRecords[idx]); }
            }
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

        private static async Task<RowResult> ApplyAsync(string sourceId, string targetKey, JsonObject row, MigrationPlan plan, ITargetAdapter target, CancellationToken cancellationToken)
        {
            JsonObject? existing = await target.FindByKeyAsync(targetKey, cancellationToken).ConfigureAwait(false);
            if (existing != null)
            {
                if (JsonNode.DeepEquals(existing, row))
                {
                    return new RowResult(sourceId, targetKey, RowOutcome.Skipped, "already-applied", "Target already contains an equivalent row for the key.", null);
                }

                if (plan.ApplyMode == ApplyMode.Insert)
                {
                    return new RowResult(sourceId, targetKey, RowOutcome.Failed, "target-key-exists", "Target key already exists and mode is Insert.", Evidence("targetKey", targetKey));
                }
            }

            WriteReceipt receipt = await target.WriteAsync(targetKey, row, plan.ApplyMode, cancellationToken).ConfigureAwait(false);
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

            JsonObject? after = target.Capabilities.CanReadBack ? await target.FindByKeyAsync(targetKey, cancellationToken).ConfigureAwait(false) : null;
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

        private static void AssertFingerprint(MigrationRunOptions options, string sourceFingerprint)
        {
            if (!string.IsNullOrWhiteSpace(options.ExpectedSourceFingerprint) && !string.Equals(options.ExpectedSourceFingerprint, sourceFingerprint, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Source fingerprint does not match the expected fingerprint. Revalidation is required.");
            }
        }

        private static RunSummary BuildSummary(RunSummaryInput input)
        {
            RunSummarySpec spec = new RunSummarySpec { PlanName = input.PlanName, PlanHash = input.PlanHash, SourceFingerprint = input.SourceFingerprint, Phase = input.Phase, DryRun = input.DryRun, Resumed = input.Resumed, Total = input.Total, Rows = input.Rows };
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
            public RecordProcessContext(MigrationPlan plan, DataMap dataMap, Dictionary<string, List<int>> keyIndex, List<DuplicateGroup> duplicates, List<SourceRecord> allRecords, ITargetAdapter target, MigrationRunOptions options)
            {
                Plan = plan;
                DataMap = dataMap;
                KeyIndex = keyIndex;
                Duplicates = duplicates;
                AllRecords = allRecords;
                Target = target;
                Options = options;
            }

            public List<SourceRecord> AllRecords { get; }
            public DataMap DataMap { get; }
            public List<DuplicateGroup> Duplicates { get; }
            public Dictionary<string, List<int>> KeyIndex { get; }
            public MigrationRunOptions Options { get; }
            public MigrationPlan Plan { get; }
            public ITargetAdapter Target { get; }
        }

        private sealed class RunState
        {
            public RunState(List<SourceRecord> sourceRecords, int startIndex, HashSet<string> committed, List<RowResult> results, string planHash, string sourceFingerprint)
            {
                SourceRecords = sourceRecords;
                StartIndex = startIndex;
                Committed = committed;
                Results = results;
                PlanHash = planHash;
                SourceFingerprint = sourceFingerprint;
            }

            public HashSet<string> Committed { get; }
            public string PlanHash { get; }
            public List<RowResult> Results { get; }
            public string SourceFingerprint { get; }
            public List<SourceRecord> SourceRecords { get; }
            public int StartIndex { get; }
        }

        private sealed class RunSummaryInput
        {
            public RunSummaryInput(string planName, string planHash, string sourceFingerprint, RunPhase phase, bool dryRun, bool resumed, int total, List<RowResult> rows)
            {
                PlanName = planName;
                PlanHash = planHash;
                SourceFingerprint = sourceFingerprint;
                Phase = phase;
                DryRun = dryRun;
                Resumed = resumed;
                Total = total;
                Rows = rows;
            }

            public bool DryRun { get; }
            public RunPhase Phase { get; }
            public string PlanHash { get; }
            public string PlanName { get; }
            public bool Resumed { get; }
            public List<RowResult> Rows { get; }
            public string SourceFingerprint { get; }
            public int Total { get; }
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
}
