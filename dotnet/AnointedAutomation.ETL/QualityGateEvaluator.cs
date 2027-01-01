// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.DataQuality;

namespace AnointedAutomation.ETL
{
    /// <summary>
    /// Evaluates declarative quality gates against source records with bounded streaming accumulators. Raw row values
    /// are never recorded in findings.
    /// </summary>
    public static class QualityGateEvaluator
    {
        /// <summary>Evaluates rules for a phase over an existing row list.</summary>
        /// <param name="rules">Rules to evaluate; only rules matching <paramref name="phase"/> run.</param>
        /// <param name="rows">Rows to evaluate.</param>
        /// <param name="phase">Phase.</param>
        /// <param name="sourceFingerprint">Observed source fingerprint for drift checks.</param>
        /// <returns>Report.</returns>
        public static QualityGateReport Evaluate(IReadOnlyList<QualityGateRule> rules, IReadOnlyList<SourceRecord> rows, QualityGatePhase phase, string sourceFingerprint)
        {
            ValidateEvaluationArguments(rules, phase, sourceFingerprint);
            if (rows == null) { throw new ArgumentNullException(nameof(rows)); }
            QualityGateStream stream = new QualityGateStream(rules, sourceFingerprint, phase);
            FeedRows(stream, rows);
            return FinalizeReport(stream, phase);
        }

        /// <summary>Evaluates rules for a phase in one streaming pass over the source without buffering records.</summary>
        /// <param name="rules">Rules to evaluate; only rules matching <paramref name="phase"/> run.</param>
        /// <param name="source">Source adapter.</param>
        /// <param name="phase">Phase.</param>
        /// <param name="sourceFingerprint">Observed source fingerprint for drift checks.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Report.</returns>
        public static async Task<QualityGateReport> EvaluateAsync(IReadOnlyList<QualityGateRule> rules, ISourceAdapter source, QualityGatePhase phase, string sourceFingerprint, CancellationToken cancellationToken)
        {
            ValidateEvaluationArguments(rules, phase, sourceFingerprint);
            if (source == null) { throw new ArgumentNullException(nameof(source)); }
            cancellationToken.ThrowIfCancellationRequested();
            QualityGateStream stream = new QualityGateStream(rules, sourceFingerprint, phase);
            await FeedRowsAsync(stream, source, cancellationToken).ConfigureAwait(false);
            return FinalizeReport(stream, phase);
        }

        private static void ValidateEvaluationArguments(IReadOnlyList<QualityGateRule> rules, QualityGatePhase phase, string sourceFingerprint)
        {
            if (rules == null) { throw new ArgumentNullException(nameof(rules)); }
            if (phase == QualityGatePhase.Unknown) { throw new ArgumentException("The quality gate phase must be specified.", nameof(phase)); }
            if (string.IsNullOrWhiteSpace(sourceFingerprint)) { throw new ArgumentException("The source fingerprint must not be empty.", nameof(sourceFingerprint)); }
        }

        private static void FeedRows(QualityGateStream stream, IReadOnlyList<SourceRecord> rows)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                SourceRecord row = rows[i];
                if (row == null) { throw new ArgumentException("The source rows contain a null entry.", nameof(rows)); }
                stream.Add(row);
            }
        }

        private static async Task FeedRowsAsync(QualityGateStream stream, ISourceAdapter source, CancellationToken cancellationToken)
        {
            await foreach (SourceRecord row in source.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (row == null) { throw new InvalidOperationException("Source adapter returned a null record."); }
                stream.Add(row);
            }
        }

        private static QualityGateReport FinalizeReport(QualityGateStream stream, QualityGatePhase phase)
        {
            stream.Complete();
            return stream.BuildReport(phase);
        }
    }

    /// <summary>Streaming gate session shared by the evaluator and the migration engine index pass.</summary>
    internal sealed class QualityGateStream
    {
        private readonly List<QualityGateFinding> allFindings = new List<QualityGateFinding>();
        private readonly List<QualityGateFinding> postLoadFindings = new List<QualityGateFinding>();
        private readonly List<QualityGateFinding> preLoadFindings = new List<QualityGateFinding>();
        private readonly HashSet<string> quarantinedSourceIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<RuleState> states = new List<RuleState>();
        private bool completed;
        private bool quarantineAll;

        internal QualityGateStream(IReadOnlyList<QualityGateRule> rules, string sourceFingerprint, QualityGatePhase? phaseFilter)
        {
            if (rules == null) { throw new ArgumentNullException(nameof(rules)); }
            if (string.IsNullOrWhiteSpace(sourceFingerprint)) { throw new ArgumentException("The source fingerprint must not be empty.", nameof(sourceFingerprint)); }
            for (int i = 0; i < rules.Count; i++)
            {
                QualityGateRule rule = rules[i];
                if (rule == null) { throw new ArgumentException("The quality gate rules contain a null entry.", nameof(rules)); }
                if (phaseFilter.HasValue && rule.Phase != phaseFilter.Value) { continue; }
                states.Add(new RuleState(rule, sourceFingerprint));
            }
        }

        internal bool HasBlockingFailure { get; private set; }
        internal bool QuarantineAll { get { return quarantineAll; } }
        internal IReadOnlyCollection<string> QuarantinedSourceIds { get { return quarantinedSourceIds; } }

        internal void Add(SourceRecord record)
        {
            if (completed) { throw new InvalidOperationException("Quality gate evaluation is already complete."); }
            for (int i = 0; i < states.Count; i++)
            {
                states[i].Add(record);
            }
        }

        internal void Complete()
        {
            if (completed) { return; }
            completed = true;
            for (int i = 0; i < states.Count; i++)
            {
                RuleState state = states[i];
                QualityGateFinding? finding = state.Complete();
                if (finding != null) { RecordFinding(state.Rule.Phase, finding, state); }
            }
        }

        internal QualityGateReport BuildReport(QualityGatePhase phase)
        {
            if (!completed) { throw new InvalidOperationException("Quality gate evaluation is not complete."); }
            if (phase == QualityGatePhase.Unknown) { throw new ArgumentException("The quality gate phase must be specified.", nameof(phase)); }
            IReadOnlyList<QualityGateFinding> findings = phase == QualityGatePhase.PreLoad ? preLoadFindings : postLoadFindings;
            return new QualityGateReport(phase, findings);
        }

        internal IReadOnlyList<QualityGateFinding> GetBlockingFindings()
        {
            return allFindings.Where(finding => finding.Action == QualityGateAction.Block).ToList();
        }

        private void RecordFinding(QualityGatePhase phase, QualityGateFinding finding, RuleState state)
        {
            allFindings.Add(finding);
            if (phase == QualityGatePhase.PreLoad) { preLoadFindings.Add(finding); } else { postLoadFindings.Add(finding); }
            if (finding.Action == QualityGateAction.Block) { HasBlockingFailure = true; }
            if (finding.Action == QualityGateAction.Quarantine) { RecordQuarantine(state); }
        }

        private void RecordQuarantine(RuleState state)
        {
            if (state.QuarantineAllAffected)
            {
                quarantineAll = true;
                return;
            }

            for (int i = 0; i < state.QuarantineCandidateIds.Count; i++)
            {
                string candidate = state.QuarantineCandidateIds[i];
                if (!string.IsNullOrWhiteSpace(candidate)) { quarantinedSourceIds.Add(candidate); }
            }
        }

        private sealed class RuleState
        {
            private const string FieldConfig = "field";
            private readonly List<string> examples = new List<string>();
            private readonly List<string> quarantineCandidateIds = new List<string>();
            private readonly string sourceFingerprint;
            private DateTimeOffset nowUtc;
            private int nulls;
            private int present;
            private bool quarantineAllAffected;
            private decimal sum;
            private int sumCount;
            private int total;
            private int violations;
            private HashSet<string>? acceptedValues;
            private Dictionary<string, int>? cardinalityCounts;
            private HashSet<string>? distinctValues;
            private DuplicateKeyTracker? duplicateTracker;
            private string? field;
            private string? invalidMessage;
            private string? invalidReasonCode;
            private string? otherField;
            private HashSet<string>? referenceKeys;
            private IReadOnlyList<string> uniqueFields = Array.Empty<string>();

            internal RuleState(QualityGateRule rule, string sourceFingerprint)
            {
                Rule = rule;
                this.sourceFingerprint = sourceFingerprint;
                if (IsRowKind(rule.Kind)) { ConfigureRow(rule); } else { ConfigureBatch(rule); }
            }

            internal bool QuarantineAllAffected { get { return quarantineAllAffected; } }
            internal IReadOnlyList<string> QuarantineCandidateIds { get { return quarantineCandidateIds; } }
            internal QualityGateRule Rule { get; }

            internal void Add(SourceRecord record)
            {
                total++;
                if (invalidReasonCode != null) { return; }
                if (IsRowKind(Rule.Kind)) { AddRow(record); } else { AddBatch(record); }
            }

            internal QualityGateFinding? Complete()
            {
                if (invalidReasonCode != null) { return BuildInvalidFinding(); }
                if (IsRowKind(Rule.Kind)) { return CompleteRow(); }
                return CompleteBatch();
            }

            private static bool IsRowKind(QualityCheckKind kind)
            {
                return kind == QualityCheckKind.NotNull || kind == QualityCheckKind.Unique || kind == QualityCheckKind.AcceptedValues
                    || kind == QualityCheckKind.CrossField || kind == QualityCheckKind.ForeignKeyExists || kind == QualityCheckKind.Cardinality
                    || kind == QualityCheckKind.Freshness;
            }

            private static string? RequireField(QualityGateRule rule)
            {
                if (string.IsNullOrWhiteSpace(rule.Field)) { return null; }
                return rule.Field;
            }

            private static IReadOnlyList<string> ResolveFields(QualityGateRule rule)
            {
                if (rule.Fields.Count > 0) { return rule.Fields; }
                if (string.IsNullOrWhiteSpace(rule.Field)) { return Array.Empty<string>(); }
                return new string[] { rule.Field };
            }

            private static int CountOutOfIntBounds(Dictionary<string, int> counts, int? min, int? max)
            {
                return counts.Values.Count(value => IsOutsideIntBounds(value, min, max));
            }

            private static bool IsOutsideIntBounds(int value, int? min, int? max)
            {
                if (min.HasValue && value < min.Value) { return true; }
                if (max.HasValue && value > max.Value) { return true; }
                return false;
            }

            private static bool Compare(decimal left, decimal right, QualityComparison comparison)
            {
                if (comparison == QualityComparison.Equal) { return left == right; }
                if (comparison == QualityComparison.NotEqual) { return left != right; }
                if (comparison == QualityComparison.LessThan) { return left < right; }
                if (comparison == QualityComparison.LessThanOrEqual) { return left <= right; }
                if (comparison == QualityComparison.GreaterThan) { return left > right; }
                if (comparison == QualityComparison.GreaterThanOrEqual) { return left >= right; }
                return false;
            }

            private static bool TryParseUtc(string? text, out DateTimeOffset value)
            {
                if (string.IsNullOrWhiteSpace(text)) { value = default; return false; }
                return DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out value);
            }

            private static bool IsFresh(JsonObject row, string fieldName, DateTimeOffset currentUtc, int maxAgeDays)
            {
                string? text = TryReadString(row, fieldName);
                if (!TryParseUtc(text, out DateTimeOffset value)) { return false; }
                double ageDays = (currentUtc - value).TotalDays;
                if (ageDays < 0) { return false; }
                return ageDays <= maxAgeDays;
            }

            private static bool HasNonEmptyValue(JsonObject row, string fieldName)
            {
                if (!TryGetProperty(row, fieldName, out JsonNode? node)) { return false; }
                if (node == null) { return false; }
                if (node is JsonValue value && value.TryGetValue<string>(out string? text))
                {
                    return !string.IsNullOrWhiteSpace(text);
                }

                return true;
            }

            private static decimal? TryReadDecimal(JsonObject row, string fieldName)
            {
                if (!TryGetProperty(row, fieldName, out JsonNode? node) || node == null) { return null; }
                if (node is not JsonValue value) { return null; }
                if (value.TryGetValue<decimal>(out decimal dec)) { return dec; }
                if (value.TryGetValue<long>(out long l)) { return l; }
                if (value.TryGetValue<int>(out int i)) { return i; }
                if (value.TryGetValue<string>(out string? text) && decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsed))
                {
                    return parsed;
                }

                return null;
            }

            private static string? TryReadString(JsonObject row, string fieldName)
            {
                if (!TryGetProperty(row, fieldName, out JsonNode? node) || node == null) { return null; }
                if (node is not JsonValue value) { return node.ToJsonString(); }
                if (value.TryGetValue<string>(out string? text)) { return text; }
                if (value.TryGetValue<long>(out long l)) { return l.ToString(CultureInfo.InvariantCulture); }
                if (value.TryGetValue<int>(out int i)) { return i.ToString(CultureInfo.InvariantCulture); }
                if (value.TryGetValue<bool>(out bool b)) { return b ? "true" : "false"; }
                if (value.TryGetValue<decimal>(out decimal d)) { return d.ToString(CultureInfo.InvariantCulture); }
                return node.ToJsonString();
            }

            private static bool TryGetProperty(JsonObject row, string fieldName, out JsonNode? node)
            {
                if (row.TryGetPropertyValue(fieldName, out node)) { return true; }
                foreach (KeyValuePair<string, JsonNode?> pair in row)
                {
                    if (!string.Equals(pair.Key, fieldName, StringComparison.OrdinalIgnoreCase)) { continue; }
                    node = pair.Value;
                    return true;
                }

                node = null;
                return false;
            }

            private static JsonObject Evidence()
            {
                return new JsonObject();
            }

            private void ConfigureRow(QualityGateRule rule)
            {
                switch (rule.Kind)
                {
                    case QualityCheckKind.NotNull: ConfigureField(rule); break;
                    case QualityCheckKind.Unique: ConfigureUnique(rule); break;
                    case QualityCheckKind.AcceptedValues: ConfigureAcceptedValues(rule); break;
                    case QualityCheckKind.CrossField: ConfigureCrossField(rule); break;
                    case QualityCheckKind.ForeignKeyExists: ConfigureForeignKey(rule); break;
                    case QualityCheckKind.Cardinality: ConfigureCardinality(rule); break;
                    case QualityCheckKind.Freshness: ConfigureFreshness(rule); break;
                }
            }

            private void ConfigureBatch(QualityGateRule rule)
            {
                switch (rule.Kind)
                {
                    case QualityCheckKind.Completeness: ConfigureCompleteness(rule); break;
                    case QualityCheckKind.AggregateInvariant: ConfigureAggregate(rule); break;
                    case QualityCheckKind.SchemaFingerprint: ConfigureSchemaFingerprint(rule); break;
                    case QualityCheckKind.RowCount: break;
                    case QualityCheckKind.NullRatio: ConfigureNullRatio(rule); break;
                    case QualityCheckKind.DistinctCount: ConfigureDistinctCount(rule); break;
                    default:
                        invalidReasonCode = "unsupported-check-kind";
                        invalidMessage = "Quality gate kind is not supported by this evaluator.";
                        break;
                }
            }

            private void ConfigureField(QualityGateRule rule)
            {
                field = RequireField(rule);
                if (field == null) { SetInvalidConfig(FieldConfig); }
            }

            private void ConfigureUnique(QualityGateRule rule)
            {
                uniqueFields = ResolveFields(rule);
                if (uniqueFields.Count == 0) { SetInvalidConfig("fields"); return; }
                duplicateTracker = new DuplicateKeyTracker(uniqueFields);
            }

            private void ConfigureAcceptedValues(QualityGateRule rule)
            {
                ConfigureField(rule);
                if (invalidReasonCode != null) { return; }
                if (rule.AcceptedValues.Count == 0) { SetInvalidConfig("acceptedValues"); return; }
                acceptedValues = new HashSet<string>(rule.AcceptedValues, StringComparer.Ordinal);
            }

            private void ConfigureCrossField(QualityGateRule rule)
            {
                ConfigureField(rule);
                if (invalidReasonCode != null) { return; }
                otherField = rule.OtherField;
                if (string.IsNullOrWhiteSpace(otherField)) { SetInvalidConfig("otherField"); return; }
                if (rule.Comparison == QualityComparison.Unknown) { SetInvalidConfig("comparison"); }
            }

            private void ConfigureForeignKey(QualityGateRule rule)
            {
                ConfigureField(rule);
                if (invalidReasonCode != null) { return; }
                if (rule.ReferenceKeys.Count == 0) { SetInvalidConfig("referenceKeys"); return; }
                referenceKeys = new HashSet<string>(rule.ReferenceKeys, StringComparer.Ordinal);
            }

            private void ConfigureCardinality(QualityGateRule rule)
            {
                ConfigureField(rule);
                if (invalidReasonCode != null) { return; }
                cardinalityCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            }

            private void ConfigureFreshness(QualityGateRule rule)
            {
                ConfigureField(rule);
                if (invalidReasonCode != null) { return; }
                if (!rule.MaxInt.HasValue || rule.MaxInt.Value < 0) { SetInvalidConfig("maxInt"); return; }
                if (!TryParseUtc(rule.ExpectedString, out nowUtc)) { SetInvalidConfig("expectedString"); }
            }

            private void ConfigureCompleteness(QualityGateRule rule)
            {
                ConfigureField(rule);
                if (invalidReasonCode != null) { return; }
                if (!rule.MinDecimal.HasValue || rule.MinDecimal.Value < 0 || rule.MinDecimal.Value > 1) { SetInvalidConfig("minDecimal"); }
            }

            private void ConfigureAggregate(QualityGateRule rule)
            {
                ConfigureField(rule);
                if (invalidReasonCode != null) { return; }
                if (rule.Comparison == QualityComparison.Unknown) { SetInvalidConfig("comparison"); return; }
                if (!rule.MinDecimal.HasValue) { SetInvalidConfig("minDecimal"); }
            }

            private void ConfigureSchemaFingerprint(QualityGateRule rule)
            {
                if (string.IsNullOrWhiteSpace(rule.ExpectedString)) { SetInvalidConfig("expectedString"); }
            }

            private void ConfigureNullRatio(QualityGateRule rule)
            {
                ConfigureField(rule);
                if (invalidReasonCode != null) { return; }
                if (!rule.MaxDecimal.HasValue || rule.MaxDecimal.Value < 0 || rule.MaxDecimal.Value > 1) { SetInvalidConfig("maxDecimal"); }
            }

            private void ConfigureDistinctCount(QualityGateRule rule)
            {
                ConfigureField(rule);
                if (invalidReasonCode != null) { return; }
                distinctValues = new HashSet<string>(StringComparer.Ordinal);
            }

            private void SetInvalidConfig(string missingField)
            {
                invalidReasonCode = "invalid-gate-config";
                invalidMessage = "Quality gate '" + Rule.Name + "' is missing required configuration '" + missingField + "'.";
            }

            private void AddRow(SourceRecord record)
            {
                switch (Rule.Kind)
                {
                    case QualityCheckKind.NotNull: AddNotNull(record); break;
                    case QualityCheckKind.Unique: AddUnique(record); break;
                    case QualityCheckKind.AcceptedValues: AddAcceptedValue(record); break;
                    case QualityCheckKind.CrossField: AddCrossField(record); break;
                    case QualityCheckKind.ForeignKeyExists: AddForeignKey(record); break;
                    case QualityCheckKind.Cardinality: AddCardinality(record); break;
                    case QualityCheckKind.Freshness: AddFreshness(record); break;
                }
            }

            private void AddBatch(SourceRecord record)
            {
                switch (Rule.Kind)
                {
                    case QualityCheckKind.Completeness: AddCompleteness(record); break;
                    case QualityCheckKind.AggregateInvariant: AddAggregate(record); break;
                    case QualityCheckKind.NullRatio: AddNullRatio(record); break;
                    case QualityCheckKind.DistinctCount: AddDistinct(record); break;
                }
            }

            private void AddNotNull(SourceRecord record)
            {
                if (HasNonEmptyValue(record.Data, field!)) { return; }
                RecordViolation(record.SourceId);
            }

            private void AddUnique(SourceRecord record)
            {
                Dictionary<string, string?> row = new Dictionary<string, string?>(StringComparer.Ordinal);
                for (int i = 0; i < uniqueFields.Count; i++)
                {
                    row[uniqueFields[i]] = TryReadString(record.Data, uniqueFields[i]);
                }

                DuplicateKeyAddResult result = duplicateTracker!.Add(row, record.SourceId);
                if (!result.IsDuplicate) { return; }
                violations += result.StartedDuplicateGroup ? 2 : 1;
                AddExample(record.SourceId);
                if (Rule.Action != QualityGateAction.Quarantine) { return; }
                if (result.StartedDuplicateGroup && !string.IsNullOrWhiteSpace(result.FirstRowTag)) { quarantineCandidateIds.Add(result.FirstRowTag); }
                quarantineCandidateIds.Add(record.SourceId);
            }

            private void AddAcceptedValue(SourceRecord record)
            {
                string? value = TryReadString(record.Data, field!);
                if (value == null) { return; }
                if (acceptedValues!.Contains(value)) { return; }
                RecordViolation(record.SourceId);
            }

            private void AddCrossField(SourceRecord record)
            {
                decimal? left = TryReadDecimal(record.Data, field!);
                decimal? right = TryReadDecimal(record.Data, otherField!);
                if (left == null || right == null) { return; }
                if (Compare(left.Value, right.Value, Rule.Comparison)) { return; }
                RecordViolation(record.SourceId);
            }

            private void AddForeignKey(SourceRecord record)
            {
                string? value = TryReadString(record.Data, field!);
                if (string.IsNullOrWhiteSpace(value)) { return; }
                if (referenceKeys!.Contains(value)) { return; }
                RecordViolation(record.SourceId);
            }

            private void AddCardinality(SourceRecord record)
            {
                string? value = TryReadString(record.Data, field!);
                if (string.IsNullOrWhiteSpace(value)) { return; }
                cardinalityCounts!.TryGetValue(value, out int current);
                cardinalityCounts[value] = current + 1;
            }

            private void AddFreshness(SourceRecord record)
            {
                if (IsFresh(record.Data, field!, nowUtc, Rule.MaxInt!.Value)) { return; }
                RecordViolation(record.SourceId);
            }

            private void AddCompleteness(SourceRecord record)
            {
                if (HasNonEmptyValue(record.Data, field!))
                {
                    present++;
                    return;
                }

                if (Rule.Action == QualityGateAction.Quarantine) { quarantineCandidateIds.Add(record.SourceId); }
            }

            private void AddAggregate(SourceRecord record)
            {
                decimal? value = TryReadDecimal(record.Data, field!);
                if (value == null) { return; }
                sum += value.Value;
                sumCount++;
            }

            private void AddNullRatio(SourceRecord record)
            {
                if (HasNonEmptyValue(record.Data, field!)) { return; }
                nulls++;
                if (Rule.Action == QualityGateAction.Quarantine) { quarantineCandidateIds.Add(record.SourceId); }
            }

            private void AddDistinct(SourceRecord record)
            {
                string? value = TryReadString(record.Data, field!);
                if (value == null) { return; }
                distinctValues!.Add(value);
            }

            private void RecordViolation(string sourceId)
            {
                violations++;
                AddExample(sourceId);
                if (Rule.Action == QualityGateAction.Quarantine) { quarantineCandidateIds.Add(sourceId); }
            }

            private void AddExample(string value)
            {
                if (examples.Count >= Rule.MaxExamples) { return; }
                examples.Add(value);
            }

            private QualityGateFinding BuildInvalidFinding()
            {
                JsonObject evidence = Evidence();
                evidence["kind"] = Rule.Kind.ToString();
                return new QualityGateFinding(Rule.Name, QualityGateAction.Block, invalidReasonCode!, invalidMessage!, 1, 1, evidence);
            }

            private QualityGateFinding? CompleteRow()
            {
                switch (Rule.Kind)
                {
                    case QualityCheckKind.NotNull:
                        return BuildCountFinding("not-null-violation", "Required field is missing or null.", violations, total, examples);
                    case QualityCheckKind.Unique:
                        return BuildCountFinding("unique-violation", "Duplicate key values found.", violations, total, examples);
                    case QualityCheckKind.AcceptedValues:
                        return BuildCountFinding("accepted-values-violation", "Field value is outside the accepted set.", violations, total, examples);
                    case QualityCheckKind.CrossField:
                        return BuildCountFinding("cross-field-violation", "Cross-field invariant failed.", violations, total, examples);
                    case QualityCheckKind.ForeignKeyExists:
                        return BuildCountFinding("foreign-key-violation", "Referenced key does not exist in the declared reference set.", violations, total, examples);
                    case QualityCheckKind.Cardinality:
                        return CompleteCardinality();
                    case QualityCheckKind.Freshness:
                        return BuildCountFinding("freshness-violation", "Field value is stale or outside the allowed freshness window.", violations, total, examples);
                    default:
                        return null;
                }
            }

            private QualityGateFinding? CompleteBatch()
            {
                switch (Rule.Kind)
                {
                    case QualityCheckKind.Completeness: return CompleteCompleteness();
                    case QualityCheckKind.AggregateInvariant: return CompleteAggregate();
                    case QualityCheckKind.SchemaFingerprint: return CompleteSchemaFingerprint();
                    case QualityCheckKind.RowCount: return CompleteRowCount();
                    case QualityCheckKind.NullRatio: return CompleteNullRatio();
                    case QualityCheckKind.DistinctCount: return CompleteDistinctCount();
                    default: return null;
                }
            }

            private QualityGateFinding? CompleteCardinality()
            {
                int violationsFound = CountOutOfIntBounds(cardinalityCounts!, Rule.MinInt, Rule.MaxInt);
                List<string> cardinalityExamples = cardinalityCounts!
                    .Where(entry => IsOutsideIntBounds(entry.Value, Rule.MinInt, Rule.MaxInt))
                    .OrderByDescending(entry => entry.Value)
                    .ThenBy(entry => entry.Key, StringComparer.Ordinal)
                    .Take(Rule.MaxExamples)
                    .Select(entry => TransformationValues.KeyHash(entry.Key))
                    .ToList();
                QualityGateFinding? finding = BuildCountFinding("cardinality-violation", "Observed key cardinality is outside the expected bounds.", violationsFound, cardinalityCounts!.Count, cardinalityExamples);
                if (finding != null && Rule.Action == QualityGateAction.Quarantine) { quarantineAllAffected = true; }
                return finding;
            }

            private QualityGateFinding? CompleteCompleteness()
            {
                int denominator = total;
                decimal ratio = denominator == 0 ? 0m : ((decimal)present) / denominator;
                if (ratio >= Rule.MinDecimal!.Value) { return null; }
                JsonObject evidence = Evidence();
                evidence["observedRatio"] = ratio;
                evidence["minimumRatio"] = Rule.MinDecimal.Value;
                return new QualityGateFinding(Rule.Name, Rule.Action, "completeness-violation", "Completeness ratio is below the configured threshold.", denominator - present, denominator, evidence);
            }

            private QualityGateFinding? CompleteAggregate()
            {
                if (Compare(sum, Rule.MinDecimal!.Value, Rule.Comparison)) { return null; }
                JsonObject evidence = Evidence();
                evidence["observedSum"] = sum;
                evidence["expectedValue"] = Rule.MinDecimal.Value;
                evidence["countedRows"] = sumCount;
                QualityGateFinding finding = new QualityGateFinding(Rule.Name, Rule.Action, "aggregate-invariant-violation", "Aggregate invariant failed.", 1, 1, evidence);
                if (Rule.Action == QualityGateAction.Quarantine) { quarantineAllAffected = true; }
                return finding;
            }

            private QualityGateFinding? CompleteSchemaFingerprint()
            {
                if (string.Equals(Rule.ExpectedString, sourceFingerprint, StringComparison.Ordinal)) { return null; }
                JsonObject evidence = Evidence();
                if (!string.IsNullOrWhiteSpace(Rule.BaselineVersion)) { evidence["baselineVersion"] = Rule.BaselineVersion; }
                evidence["expectedFingerprint"] = Rule.ExpectedString;
                evidence["observedFingerprint"] = sourceFingerprint;
                QualityGateFinding finding = new QualityGateFinding(Rule.Name, Rule.Action, "schema-drift-detected", "Observed source fingerprint does not match the approved baseline.", 1, 1, evidence);
                if (Rule.Action == QualityGateAction.Quarantine) { quarantineAllAffected = true; }
                return finding;
            }

            private QualityGateFinding? CompleteRowCount()
            {
                if (!IsOutsideIntBounds(total, Rule.MinInt, Rule.MaxInt)) { return null; }
                JsonObject evidence = Evidence();
                evidence["observedRows"] = total;
                if (Rule.MinInt.HasValue) { evidence["minRows"] = Rule.MinInt.Value; }
                if (Rule.MaxInt.HasValue) { evidence["maxRows"] = Rule.MaxInt.Value; }
                string reason = total == 0 ? "zero-row-source" : "row-count-out-of-bounds";
                QualityGateFinding finding = new QualityGateFinding(Rule.Name, Rule.Action, reason, "Observed row count is outside the expected bounds.", 1, 1, evidence);
                if (Rule.Action == QualityGateAction.Quarantine) { quarantineAllAffected = true; }
                return finding;
            }

            private QualityGateFinding? CompleteNullRatio()
            {
                int denominator = total;
                decimal ratio = denominator == 0 ? 0m : ((decimal)nulls) / denominator;
                if (ratio <= Rule.MaxDecimal!.Value) { return null; }
                JsonObject evidence = Evidence();
                evidence["observedNullRatio"] = ratio;
                evidence["maxNullRatio"] = Rule.MaxDecimal.Value;
                return new QualityGateFinding(Rule.Name, Rule.Action, "null-ratio-drift", "Observed null ratio exceeds the approved threshold.", nulls, denominator, evidence);
            }

            private QualityGateFinding? CompleteDistinctCount()
            {
                int count = distinctValues!.Count;
                if (!IsOutsideIntBounds(count, Rule.MinInt, Rule.MaxInt)) { return null; }
                JsonObject evidence = Evidence();
                evidence["observedDistinctCount"] = count;
                if (Rule.MinInt.HasValue) { evidence["minDistinctCount"] = Rule.MinInt.Value; }
                if (Rule.MaxInt.HasValue) { evidence["maxDistinctCount"] = Rule.MaxInt.Value; }
                QualityGateFinding finding = new QualityGateFinding(Rule.Name, Rule.Action, "distinct-count-out-of-bounds", "Observed distinct count is outside the expected bounds.", 1, 1, evidence);
                if (Rule.Action == QualityGateAction.Quarantine) { quarantineAllAffected = true; }
                return finding;
            }

            private QualityGateFinding? BuildCountFinding(string reasonCode, string message, int violationCount, int denominator, List<string> exampleList)
            {
                if (violationCount <= Rule.MaxViolations) { return null; }
                JsonObject evidence = Evidence();
                evidence["violations"] = violationCount;
                evidence["denominator"] = denominator;
                evidence["maxViolations"] = Rule.MaxViolations;
                if (exampleList.Count > 0)
                {
                    JsonArray arr = new JsonArray();
                    for (int i = 0; i < exampleList.Count; i++) { arr.Add(exampleList[i]); }
                    evidence["examples"] = arr;
                }

                return new QualityGateFinding(Rule.Name, Rule.Action, reasonCode, message, violationCount, denominator, evidence);
            }
        }
    }
}
