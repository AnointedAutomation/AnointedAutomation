// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.DataMigration;
using AnointedAutomation.DataQuality;
using AnointedAutomation.Matching;


namespace AnointedAutomation.ETL
{

    /// <summary>Runs a read-only data health recipe against any <see cref="ISourceAdapter"/> and never writes.</summary>
    public static class DataHealthReportEngine
    {
        /// <summary>Runs a health recipe against one source with default options and no related sources.</summary>
        /// <param name="source">Source adapter; it is opened read-only.</param>
        /// <param name="recipe">Validated health recipe.</param>
        /// <param name="cancellationToken">Cancellation token with the caller's timeout.</param>
        /// <returns>The health report.</returns>
        public static Task<DataHealthReport> RunAsync(ISourceAdapter source, DataHealthRecipe recipe, CancellationToken cancellationToken)
        {
            return RunAsync(
                source,
                recipe,
                new Dictionary<string, ISourceAdapter>(StringComparer.Ordinal),
                new DataHealthOptions(),
                cancellationToken);
        }

        /// <summary>Runs a health recipe against one source and related read-only sources with default options.</summary>
        /// <param name="source">Source adapter; it is opened read-only.</param>
        /// <param name="recipe">Validated health recipe.</param>
        /// <param name="relatedSources">Read-only adapters keyed by object name for reference checks.</param>
        /// <param name="cancellationToken">Cancellation token with the caller's timeout.</param>
        /// <returns>The health report.</returns>
        public static Task<DataHealthReport> RunAsync(
            ISourceAdapter source,
            DataHealthRecipe recipe,
            IReadOnlyDictionary<string, ISourceAdapter> relatedSources,
            CancellationToken cancellationToken)
        {
            return RunAsync(source, recipe, relatedSources, new DataHealthOptions(), cancellationToken);
        }

        /// <summary>
        /// Runs a health recipe against one source and any related read-only sources. Only capability checks, schema
        /// discovery and reads occur; a source that grants write permission is still only read. The caller supplies
        /// the timeout through <paramref name="cancellationToken"/>.
        /// </summary>
        /// <param name="source">Source adapter; it is opened read-only.</param>
        /// <param name="recipe">Validated health recipe.</param>
        /// <param name="relatedSources">Read-only adapters keyed by object name for reference checks.</param>
        /// <param name="options">Read bound, sample size and masking.</param>
        /// <param name="cancellationToken">Cancellation token with the caller's timeout.</param>
        /// <returns>The health report.</returns>
        public static async Task<DataHealthReport> RunAsync(
            ISourceAdapter source,
            DataHealthRecipe recipe,
            IReadOnlyDictionary<string, ISourceAdapter> relatedSources,
            DataHealthOptions options,
            CancellationToken cancellationToken)
        {
            if (source == null) { throw new ArgumentNullException(nameof(source)); }
            if (recipe == null) { throw new ArgumentNullException(nameof(recipe)); }
            if (relatedSources == null) { throw new ArgumentNullException(nameof(relatedSources)); }
            if (options == null) { throw new ArgumentNullException(nameof(options)); }

            recipe.Validate();
            cancellationToken.ThrowIfCancellationRequested();

            if (!source.Capabilities.CanRead)
            {
                throw new DataHealthException("The source '" + source.Name + "' does not declare read capability.");
            }

            DataSchema schema = await source.DiscoverSchemaAsync(cancellationToken).ConfigureAwait(false);
            if (!string.Equals(schema.Name, recipe.ObjectName, StringComparison.Ordinal))
            {
                throw new DataHealthException("The source schema '" + schema.Name + "' does not match the recipe object '" + recipe.ObjectName + "'.");
            }

            SchemaProfile profile = await BuildProfileAsync(source, schema, recipe, cancellationToken).ConfigureAwait(false);
            SchemaSample schemaSample = await SchemaSampler.SampleAsync(source, profile, recipe.ObjectName, options.MaxRecords, cancellationToken).ConfigureAwait(false);
            ReadOutcome primary = await ReadRowsAsync(source, options.MaxRecords, cancellationToken).ConfigureAwait(false);

            Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string?>>> relatedRows =
                new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string?>>>(StringComparer.Ordinal);
            List<DataHealthFinding> findings = new List<DataHealthFinding>();
            CollectRequiredAndFormat(primary.Rows, recipe, options, findings);
            CollectDuplicates(primary.Rows, recipe, options, findings, cancellationToken);
            await CollectReferencesAsync(primary.Rows, recipe, relatedSources, relatedRows, options, findings, cancellationToken).ConfigureAwait(false);
            CollectRanges(primary.Rows, recipe, options, findings);

            return new DataHealthReport(recipe, source, profile.Fingerprint(), primary.Rows.Count, primary.ReachedLimit, schemaSample, findings);
        }

        private static async Task<SchemaProfile> BuildProfileAsync(ISourceAdapter source, DataSchema schema, DataHealthRecipe recipe, CancellationToken cancellationToken)
        {
            ISchemaProfileProvider? provider = source as ISchemaProfileProvider;
            if (provider != null)
            {
                return await provider.ProfileSchemaAsync(cancellationToken).ConfigureAwait(false);
            }

            string keyField = recipe.KeyFields != null && recipe.KeyFields.Count > 0 ? recipe.KeyFields[0] : schema.Fields[0].Name;
            return SchemaProfiler.FromDataSchema(schema, SchemaObjectKind.Table, keyField, source.Capabilities);
        }

        private static async Task<ReadOutcome> ReadRowsAsync(ISourceAdapter source, int maxRecords, CancellationToken cancellationToken)
        {
            List<IReadOnlyDictionary<string, string?>> rows = new List<IReadOnlyDictionary<string, string?>>();
            bool reached = false;
            await foreach (SourceRecord record in source.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                cancellationToken.ThrowIfCancellationRequested();
                rows.Add(ToRow(record.Data));
                if (rows.Count == maxRecords)
                {
                    reached = true;
                    break;
                }
            }

            return new ReadOutcome(rows, reached);
        }

        private static IReadOnlyDictionary<string, string?> ToRow(JsonObject data)
        {
            Dictionary<string, string?> values = new Dictionary<string, string?>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, JsonNode?> property in data)
            {
                values[property.Key] = ToText(property.Value);
            }

            return new ReadOnlyDictionary<string, string?>(values);
        }

        private static string? ToText(JsonNode? node)
        {
            if (node == null)
            {
                return null;
            }

            JsonValue? value = node as JsonValue;
            if (value != null)
            {
                if (value.TryGetValue<string>(out string? text)) { return text; }
                if (value.TryGetValue<bool>(out bool flag)) { return flag ? "true" : "false"; }
                return node.ToJsonString();
            }

            return node.ToJsonString();
        }

        private static void CollectRequiredAndFormat(
            IReadOnlyList<IReadOnlyDictionary<string, string?>> rows,
            DataHealthRecipe recipe,
            DataHealthOptions options,
            List<DataHealthFinding> findings)
        {
            if (recipe.RequiredFields != null)
            {
                for (int i = 0; i < recipe.RequiredFields.Count; i++)
                {
                    string field = recipe.RequiredFields[i];
                    IReadOnlyList<QualityFinding> found = DataQualityEngine.Check(rows, new IFieldCheck[] { new RequiredCheck(field) });
                    Accumulator accumulator = new Accumulator(DataHealthFindingKind.MissingRequired, field, "required", options);
                    for (int f = 0; f < found.Count; f++)
                    {
                        accumulator.AddRaw("row " + found[f].Row.ToString(CultureInfo.InvariantCulture));
                    }

                    AddIfPresent(accumulator, findings);
                }
            }

            if (recipe.FormatChecks != null)
            {
                for (int i = 0; i < recipe.FormatChecks.Count; i++)
                {
                    DataHealthFormatRule rule = recipe.FormatChecks[i];
                    IReadOnlyList<QualityFinding> found = DataQualityEngine.Check(rows, new IFieldCheck[] { new RegexCheck(rule.Field, rule.Pattern) });
                    Accumulator accumulator = new Accumulator(DataHealthFindingKind.FormatMismatch, rule.Field, rule.RuleId, options);
                    for (int f = 0; f < found.Count; f++)
                    {
                        accumulator.AddValue(Get(rows[found[f].Row], rule.Field));
                    }

                    AddIfPresent(accumulator, findings);
                }
            }
        }

        private static void CollectDuplicates(
            IReadOnlyList<IReadOnlyDictionary<string, string?>> rows,
            DataHealthRecipe recipe,
            DataHealthOptions options,
            List<DataHealthFinding> findings,
            CancellationToken cancellationToken)
        {
            if (recipe.KeyFields != null && recipe.KeyFields.Count > 0)
            {
                CollectExactDuplicates(rows, recipe.KeyFields, options, findings);
            }

            if (recipe.MatchFields != null && recipe.MatchFields.Count > 0)
            {
                CollectProbableDuplicates(rows, recipe, options, findings, cancellationToken);
            }
        }

        private static void CollectExactDuplicates(
            IReadOnlyList<IReadOnlyDictionary<string, string?>> rows,
            IReadOnlyList<string> keyFields,
            DataHealthOptions options,
            List<DataHealthFinding> findings)
        {
            DuplicateReport report = DataQualityEngine.FindDuplicates(rows, keyFields);
            Accumulator accumulator = new Accumulator(DataHealthFindingKind.ExactDuplicate, string.Join("+", keyFields), "duplicate-key", options);
            for (int g = 0; g < report.Groups.Count; g++)
            {
                DuplicateGroup group = report.Groups[g];
                for (int row = 0; row < group.Count; row++)
                {
                    accumulator.AddValue(string.Join("|", group.KeyValues));
                }
            }

            AddIfPresent(accumulator, findings);
        }

        internal static void CollectProbableDuplicates(
            IReadOnlyList<IReadOnlyDictionary<string, string?>> rows,
            DataHealthRecipe recipe,
            DataHealthOptions options,
            List<DataHealthFinding> findings,
            CancellationToken cancellationToken)
        {
            List<MigrationRecord> records = new List<MigrationRecord>(rows.Count);
            Dictionary<string, int> indexById = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < rows.Count; i++)
            {
                string id = i.ToString(CultureInfo.InvariantCulture);
                records.Add(new MigrationRecord(id, rows[i]));
                indexById.Add(id, i);
            }

            List<MatchField<MigrationRecord>> fields = new List<MatchField<MigrationRecord>>(recipe.MatchFields!.Count);
            for (int i = 0; i < recipe.MatchFields.Count; i++)
            {
                DataHealthMatchField field = recipe.MatchFields[i];
                fields.Add(new MatchField<MigrationRecord>(field.Field, field.Weight, record => Get(record.Fields, field.Field)));
            }

            List<string> blockingFields = new List<string> { recipe.MatchFields[0].Field };
            MatchingConfiguration configuration = new MatchingConfiguration(
                Array.Empty<string>(),
                blockingFields,
                fields,
                new MatchingConfiguration.ScoreBounds(recipe.MatchThreshold!.Value, recipe.MatchAmbiguityMargin!.Value),
                recipe.MatchIgnoreCase,
                options.MaxCandidatesPerBlock,
                options.MaxComparisonsPerBlock,
                SurvivorPolicy.Manual);
            IReadOnlyList<ProbableDuplicatePair> pairs = DataMigrationEngine.FindProbableDuplicatePairs(records, configuration, cancellationToken, out int truncatedBlocks);
            Accumulator accumulator = new Accumulator(DataHealthFindingKind.ProbableDuplicate, "match-fields", "probable-duplicate", options);
            foreach (ProbableDuplicatePair pair in pairs)
            {
                accumulator.AddRaw(
                    "row " + indexById[pair.FirstId].ToString(CultureInfo.InvariantCulture) +
                    " ~ row " + indexById[pair.SecondId].ToString(CultureInfo.InvariantCulture));
            }

            AddIfPresent(accumulator, findings);
            if (truncatedBlocks > 0)
            {
                findings.Add(new DataHealthFinding(
                    DataHealthFindingKind.ProbableDuplicate,
                    "match-fields",
                    "probable-duplicate-blocked",
                    truncatedBlocks,
                    new[] { "blocks over MaxCandidatesPerBlock=" + options.MaxCandidatesPerBlock + " or MaxComparisonsPerBlock=" + options.MaxComparisonsPerBlock + " were not compared" }));
            }
        }

        private static async Task CollectReferencesAsync(
            IReadOnlyList<IReadOnlyDictionary<string, string?>> primaryRows,
            DataHealthRecipe recipe,
            IReadOnlyDictionary<string, ISourceAdapter> relatedSources,
            Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string?>>> cache,
            DataHealthOptions options,
            List<DataHealthFinding> findings,
            CancellationToken cancellationToken)
        {
            if (recipe.References == null)
            {
                return;
            }

            for (int i = 0; i < recipe.References.Count; i++)
            {
                DataHealthReferenceRule reference = recipe.References[i];
                IReadOnlyList<IReadOnlyDictionary<string, string?>> targetRows = await ResolveRowsAsync(
                    reference.ToObject,
                    primaryRows,
                    recipe.ObjectName,
                    relatedSources,
                    cache,
                    options,
                    cancellationToken).ConfigureAwait(false);
                HashSet<string> targetKeys = new HashSet<string>(StringComparer.Ordinal);
                for (int r = 0; r < targetRows.Count; r++)
                {
                    string? key = Get(targetRows[r], reference.ToField);
                    if (!string.IsNullOrWhiteSpace(key))
                    {
                        targetKeys.Add(key);
                    }
                }

                Accumulator accumulator = new Accumulator(DataHealthFindingKind.OrphanReference, reference.FromField, "orphan-reference", options);
                for (int r = 0; r < primaryRows.Count; r++)
                {
                    string? value = Get(primaryRows[r], reference.FromField);
                    if (!string.IsNullOrWhiteSpace(value) && !targetKeys.Contains(value))
                    {
                        accumulator.AddValue(value);
                    }
                }

                AddIfPresent(accumulator, findings);
            }
        }

        private static async Task<IReadOnlyList<IReadOnlyDictionary<string, string?>>> ResolveRowsAsync(
            string objectName,
            IReadOnlyList<IReadOnlyDictionary<string, string?>> primaryRows,
            string primaryObjectName,
            IReadOnlyDictionary<string, ISourceAdapter> relatedSources,
            Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string?>>> cache,
            DataHealthOptions options,
            CancellationToken cancellationToken)
        {
            if (string.Equals(objectName, primaryObjectName, StringComparison.Ordinal))
            {
                return primaryRows;
            }

            if (cache.TryGetValue(objectName, out IReadOnlyList<IReadOnlyDictionary<string, string?>>? cached))
            {
                return cached;
            }

            if (!relatedSources.TryGetValue(objectName, out ISourceAdapter? related))
            {
                throw new DataHealthException("The recipe references object '" + objectName + "', but no related source was supplied for it.");
            }

            if (!related.Capabilities.CanRead)
            {
                throw new DataHealthException("The related source '" + related.Name + "' does not declare read capability.");
            }

            ReadOutcome outcome = await ReadRowsAsync(related, options.MaxRecords, cancellationToken).ConfigureAwait(false);
            cache[objectName] = outcome.Rows;
            return outcome.Rows;
        }

        private static void CollectRanges(
            IReadOnlyList<IReadOnlyDictionary<string, string?>> rows,
            DataHealthRecipe recipe,
            DataHealthOptions options,
            List<DataHealthFinding> findings)
        {
            if (recipe.DateRanges != null)
            {
                for (int i = 0; i < recipe.DateRanges.Count; i++)
                {
                    CollectDateRange(rows, recipe.DateRanges[i], options, findings);
                }
            }

            if (recipe.AmountRanges != null)
            {
                for (int i = 0; i < recipe.AmountRanges.Count; i++)
                {
                    CollectAmountRange(rows, recipe.AmountRanges[i], options, findings);
                }
            }
        }

        private static void CollectDateRange(
            IReadOnlyList<IReadOnlyDictionary<string, string?>> rows,
            DataHealthDateRangeRule rule,
            DataHealthOptions options,
            List<DataHealthFinding> findings)
        {
            Accumulator outliers = new Accumulator(DataHealthFindingKind.DateOutlier, rule.Field, "date-outlier", options);
            Accumulator parse = new Accumulator(DataHealthFindingKind.FormatMismatch, rule.Field, "date-parse", options);
            for (int r = 0; r < rows.Count; r++)
            {
                string? value = Get(rows[r], rule.Field);
                if (string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                if (!DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset parsed))
                {
                    parse.AddValue(value);
                    continue;
                }

                if (IsDateOutside(parsed, rule))
                {
                    outliers.AddValue(value);
                }
            }

            AddIfPresent(parse, findings);
            AddIfPresent(outliers, findings);
        }

        private static bool IsDateOutside(DateTimeOffset value, DataHealthDateRangeRule rule)
        {
            if (rule.Min != null && value < rule.Min.Value)
            {
                return true;
            }

            return rule.Max != null && value > rule.Max.Value;
        }

        private static void CollectAmountRange(
            IReadOnlyList<IReadOnlyDictionary<string, string?>> rows,
            DataHealthAmountRangeRule rule,
            DataHealthOptions options,
            List<DataHealthFinding> findings)
        {
            Accumulator outliers = new Accumulator(DataHealthFindingKind.AmountOutlier, rule.Field, "amount-outlier", options);
            Accumulator parse = new Accumulator(DataHealthFindingKind.FormatMismatch, rule.Field, "amount-parse", options);
            for (int r = 0; r < rows.Count; r++)
            {
                string? value = Get(rows[r], rule.Field);
                if (string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                if (!decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal parsed))
                {
                    parse.AddValue(value);
                    continue;
                }

                if (IsAmountOutside(parsed, rule))
                {
                    outliers.AddValue(value);
                }
            }

            AddIfPresent(parse, findings);
            AddIfPresent(outliers, findings);
        }

        private static bool IsAmountOutside(decimal value, DataHealthAmountRangeRule rule)
        {
            if (rule.Min != null && value < rule.Min.Value)
            {
                return true;
            }

            return rule.Max != null && value > rule.Max.Value;
        }

        private static string? Get(IReadOnlyDictionary<string, string?> row, string field)
        {
            if (row.TryGetValue(field, out string? value))
            {
                return value;
            }

            return null;
        }

        private static void AddIfPresent(Accumulator accumulator, List<DataHealthFinding> findings)
        {
            DataHealthFinding? finding = accumulator.Build();
            if (finding != null)
            {
                findings.Add(finding);
            }
        }

        private sealed class ReadOutcome
        {
            internal ReadOutcome(IReadOnlyList<IReadOnlyDictionary<string, string?>> rows, bool reachedLimit)
            {
                Rows = rows;
                ReachedLimit = reachedLimit;
            }

            internal bool ReachedLimit { get; }

            internal IReadOnlyList<IReadOnlyDictionary<string, string?>> Rows { get; }
        }

        private sealed class Accumulator
        {
            private int count;
            private readonly DataHealthFindingKind kind;
            private readonly string field;
            private readonly DataHealthOptions options;
            private readonly string ruleId;
            private readonly List<string> samples = new List<string>();

            internal Accumulator(DataHealthFindingKind kind, string field, string ruleId, DataHealthOptions options)
            {
                this.kind = kind;
                this.field = field;
                this.options = options;
                this.ruleId = ruleId;
            }

            internal void AddValue(string? value)
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(value), "A sample value must be present.");
                }

                count++;
                if (samples.Count >= options.SampleLimit)
                {
                    return;
                }

                if (options.IncludeUnmaskedSamples)
                {
                    samples.Add(value);
                    return;
                }

                samples.Add(Mask(value));
            }

            internal void AddRaw(string text)
            {
                count++;
                if (samples.Count < options.SampleLimit)
                {
                    samples.Add(text);
                }
            }

            internal DataHealthFinding? Build()
            {
                if (count == 0)
                {
                    return null;
                }

                return new DataHealthFinding(kind, field, ruleId, count, samples);
            }

            private static string Mask(string value)
            {
                if (value.Length == 0)
                {
                    return string.Empty;
                }

                StringBuilder builder = new StringBuilder(value.Length);
                for (int i = 0; i < value.Length; i++)
                {
                    builder.Append('*');
                }

                return builder.ToString();
            }
        }
    }

}
