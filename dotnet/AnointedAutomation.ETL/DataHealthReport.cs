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
    /// <summary>The category of one data health finding.</summary>
    public enum DataHealthFindingKind
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,
        /// <summary>A required field is missing or blank.</summary>
        MissingRequired = 1,
        /// <summary>A value does not match a declared format.</summary>
        FormatMismatch = 2,
        /// <summary>Rows share an exact composite key.</summary>
        ExactDuplicate = 3,
        /// <summary>Two rows are probable duplicates under the Matching score threshold.</summary>
        ProbableDuplicate = 4,
        /// <summary>A reference points to a key that does not exist.</summary>
        OrphanReference = 5,
        /// <summary>A date falls outside the declared range.</summary>
        DateOutlier = 6,
        /// <summary>An amount falls outside the declared range.</summary>
        AmountOutlier = 7
    }

    /// <summary>One finding count with a bounded, redacted sample of the values that produced it.</summary>
    public sealed class DataHealthFinding
    {
        /// <summary>Creates a finding.</summary>
        /// <param name="kind">Finding category.</param>
        /// <param name="field">Field or key the finding applies to.</param>
        /// <param name="ruleId">Stable rule id.</param>
        /// <param name="count">Number of records or pairs found.</param>
        /// <param name="samples">Bounded sample values; masked unless the caller explicitly opted out.</param>
        public DataHealthFinding(DataHealthFindingKind kind, string field, string ruleId, int count, IReadOnlyList<string> samples)
        {
            if (kind == DataHealthFindingKind.Unknown) { throw new ArgumentException("The finding kind must be specified.", nameof(kind)); }
            if (string.IsNullOrWhiteSpace(field)) { throw new ArgumentException("The finding field must not be empty.", nameof(field)); }
            if (string.IsNullOrWhiteSpace(ruleId)) { throw new ArgumentException("The finding rule id must not be empty.", nameof(ruleId)); }
            if (count < 0) { throw new ArgumentOutOfRangeException(nameof(count), "The finding count must not be negative."); }
            if (samples == null) { throw new ArgumentNullException(nameof(samples)); }

            List<string> copy = new List<string>(samples.Count);
            for (int i = 0; i < samples.Count; i++)
            {
                if (samples[i] == null) { throw new ArgumentException("The finding samples contain a null entry.", nameof(samples)); }
                copy.Add(samples[i]);
            }

            Count = count;
            Field = field;
            Kind = kind;
            RuleId = ruleId;
            Samples = copy.AsReadOnly();
        }

        /// <summary>Gets the number of records or pairs found.</summary>
        [JsonPropertyOrder(3)]
        public int Count { get; }

        /// <summary>Gets the field or key the finding applies to.</summary>
        [JsonPropertyOrder(1)]
        public string Field { get; }

        /// <summary>Gets the finding category.</summary>
        [JsonPropertyOrder(0)]
        public DataHealthFindingKind Kind { get; }

        /// <summary>Gets the stable rule id.</summary>
        [JsonPropertyOrder(2)]
        public string RuleId { get; }

        /// <summary>Gets the bounded sample; values are masked unless the caller explicitly opted out.</summary>
        [JsonPropertyOrder(4)]
        public IReadOnlyList<string> Samples { get; }
    }

    /// <summary>One count in the machine-readable health summary.</summary>
    public sealed class DataHealthFindingCount
    {
        /// <summary>Creates a finding count.</summary>
        /// <param name="kind">Finding category.</param>
        /// <param name="field">Field or key.</param>
        /// <param name="ruleId">Stable rule id.</param>
        /// <param name="count">Count.</param>
        public DataHealthFindingCount(DataHealthFindingKind kind, string field, string ruleId, int count)
        {
            if (kind == DataHealthFindingKind.Unknown) { throw new ArgumentException("The finding kind must be specified.", nameof(kind)); }
            if (count < 0) { throw new ArgumentOutOfRangeException(nameof(count), "The finding count must not be negative."); }
            Count = count;
            Field = field;
            Kind = kind;
            RuleId = ruleId;
        }

        /// <summary>Gets the count.</summary>
        [JsonPropertyOrder(3)]
        public int Count { get; }

        /// <summary>Gets the field or key.</summary>
        [JsonPropertyOrder(1)]
        public string Field { get; }

        /// <summary>Gets the finding category.</summary>
        [JsonPropertyOrder(0)]
        public DataHealthFindingKind Kind { get; }

        /// <summary>Gets the stable rule id.</summary>
        [JsonPropertyOrder(2)]
        public string RuleId { get; }
    }

    /// <summary>One field's sampled shape in the machine-readable health summary.</summary>
    public sealed class DataHealthFieldSummary
    {
        /// <summary>Creates a field summary.</summary>
        /// <param name="fieldPath">Field path.</param>
        /// <param name="declaredType">Declared provider-neutral type name.</param>
        /// <param name="missing">Count of absent properties.</param>
        /// <param name="nullCount">Count of present nulls.</param>
        /// <param name="empty">Count of empty strings, arrays or objects.</param>
        /// <param name="observed">Count of present non-null values.</param>
        /// <param name="typeMismatch">True when an observed value kind does not fit the declared shape.</param>
        public DataHealthFieldSummary(string fieldPath, string declaredType, long missing, long nullCount, long empty, long observed, bool typeMismatch)
        {
            DeclaredType = declaredType;
            Empty = empty;
            FieldPath = fieldPath;
            Missing = missing;
            NullCount = nullCount;
            Observed = observed;
            TypeMismatch = typeMismatch;
        }

        /// <summary>Gets the declared provider-neutral type name.</summary>
        [JsonPropertyOrder(1)]
        public string DeclaredType { get; }

        /// <summary>Gets the count of empty strings, arrays or objects.</summary>
        [JsonPropertyOrder(4)]
        public long Empty { get; }

        /// <summary>Gets the field path.</summary>
        [JsonPropertyOrder(0)]
        public string FieldPath { get; }

        /// <summary>Gets the count of absent properties.</summary>
        [JsonPropertyOrder(2)]
        public long Missing { get; }

        /// <summary>Gets the count of present null values.</summary>
        [JsonPropertyOrder(3)]
        public long NullCount { get; }

        /// <summary>Gets the count of present non-null values.</summary>
        [JsonPropertyOrder(5)]
        public long Observed { get; }

        /// <summary>Gets whether an observed value kind does not fit the declared shape.</summary>
        [JsonPropertyOrder(6)]
        public bool TypeMismatch { get; }
    }

    /// <summary>The machine-readable health summary another recipe can take as its starting plan.</summary>
    public sealed class DataHealthSummary
    {
        private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
        {
            WriteIndented = false,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        /// <summary>Creates a summary.</summary>
        /// <param name="objectName">Source object name.</param>
        /// <param name="schemaFingerprint">Profile fingerprint.</param>
        /// <param name="totalRecords">Records read.</param>
        /// <param name="reachedRecordLimit">True when reading stopped at the configured bound.</param>
        /// <param name="fields">Per-field sampled shape.</param>
        /// <param name="findingCounts">Exact finding counts.</param>
        public DataHealthSummary(
            string objectName,
            string schemaFingerprint,
            int totalRecords,
            bool reachedRecordLimit,
            IReadOnlyList<DataHealthFieldSummary> fields,
            IReadOnlyList<DataHealthFindingCount> findingCounts)
        {
            if (string.IsNullOrWhiteSpace(objectName)) { throw new ArgumentException("The summary object name must not be empty.", nameof(objectName)); }
            if (string.IsNullOrWhiteSpace(schemaFingerprint)) { throw new ArgumentException("The summary schema fingerprint must not be empty.", nameof(schemaFingerprint)); }
            if (fields == null) { throw new ArgumentNullException(nameof(fields)); }
            if (findingCounts == null) { throw new ArgumentNullException(nameof(findingCounts)); }

            FindingCounts = new ReadOnlyCollection<DataHealthFindingCount>(new List<DataHealthFindingCount>(findingCounts));
            Fields = new ReadOnlyCollection<DataHealthFieldSummary>(new List<DataHealthFieldSummary>(fields));
            ObjectName = objectName;
            ReachedRecordLimit = reachedRecordLimit;
            SchemaFingerprint = schemaFingerprint;
            TotalRecords = totalRecords;
        }

        /// <summary>Gets the per-field sampled shape.</summary>
        [JsonPropertyOrder(4)]
        public IReadOnlyList<DataHealthFieldSummary> Fields { get; }

        /// <summary>Gets the exact finding counts.</summary>
        [JsonPropertyOrder(5)]
        public IReadOnlyList<DataHealthFindingCount> FindingCounts { get; }

        /// <summary>Gets the source object name.</summary>
        [JsonPropertyOrder(0)]
        public string ObjectName { get; }

        /// <summary>Gets whether reading stopped at the configured bound.</summary>
        [JsonPropertyOrder(3)]
        public bool ReachedRecordLimit { get; }

        /// <summary>Gets the profile fingerprint.</summary>
        [JsonPropertyOrder(1)]
        public string SchemaFingerprint { get; }

        /// <summary>Gets the number of records read.</summary>
        [JsonPropertyOrder(2)]
        public int TotalRecords { get; }

        /// <summary>Serializes the summary to JSON.</summary>
        /// <returns>Stable summary JSON.</returns>
        public string ToJson()
        {
            return JsonSerializer.Serialize(this, SerializerOptions);
        }
    }

    /// <summary>One read-only health run: counts, a small redacted sample per finding and a machine-readable summary.</summary>
    public sealed class DataHealthReport
    {
        private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
        {
            WriteIndented = false,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        /// <summary>Creates a report from a completed read-only health run.</summary>
        /// <param name="recipe">The validated recipe.</param>
        /// <param name="source">The read-only source adapter.</param>
        /// <param name="schemaFingerprint">Source profile fingerprint.</param>
        /// <param name="totalRecords">Records read.</param>
        /// <param name="reachedRecordLimit">True when reading stopped at the configured bound.</param>
        /// <param name="schemaSample">Schema counts from the bounded sampler.</param>
        /// <param name="findings">Findings in deterministic recipe order.</param>
        public DataHealthReport(
            DataHealthRecipe recipe,
            ISourceAdapter source,
            string schemaFingerprint,
            int totalRecords,
            bool reachedRecordLimit,
            SchemaSample schemaSample,
            IReadOnlyList<DataHealthFinding> findings)
        {
            if (recipe == null) { throw new ArgumentNullException(nameof(recipe)); }
            if (source == null) { throw new ArgumentNullException(nameof(source)); }
            if (schemaSample == null) { throw new ArgumentNullException(nameof(schemaSample)); }
            if (findings == null) { throw new ArgumentNullException(nameof(findings)); }

            List<DataHealthFinding> findingCopy = new List<DataHealthFinding>(findings);
            List<DataHealthFieldSummary> fields = new List<DataHealthFieldSummary>(schemaSample.Fields.Count);
            for (int i = 0; i < schemaSample.Fields.Count; i++)
            {
                FieldSample field = schemaSample.Fields[i];
                fields.Add(new DataHealthFieldSummary(
                    field.FieldPath,
                    field.ValueKinds.DeclaredType.ToString(),
                    field.Missing,
                    field.NullCount,
                    field.Empty,
                    field.Observed,
                    field.TypeMismatch));
            }

            List<DataHealthFindingCount> counts = new List<DataHealthFindingCount>(findingCopy.Count);
            for (int i = 0; i < findingCopy.Count; i++)
            {
                DataHealthFinding finding = findingCopy[i];
                counts.Add(new DataHealthFindingCount(finding.Kind, finding.Field, finding.RuleId, finding.Count));
            }

            Findings = new ReadOnlyCollection<DataHealthFinding>(findingCopy);
            ObjectName = recipe.ObjectName;
            PlanVersion = recipe.PlanVersion;
            ReadOnly = true;
            RecipeName = recipe.Name;
            ReachedRecordLimit = reachedRecordLimit;
            SchemaFingerprint = schemaFingerprint;
            SchemaSample = schemaSample;
            SourceAllowsWrite = source.Capabilities.CanWrite;
            SourceName = source.Name;
            TotalRecords = totalRecords;
            Summary = new DataHealthSummary(recipe.ObjectName, schemaFingerprint, totalRecords, reachedRecordLimit, fields, counts);
        }

        /// <summary>Gets the findings in deterministic recipe order.</summary>
        [JsonPropertyOrder(9)]
        public IReadOnlyList<DataHealthFinding> Findings { get; }

        /// <summary>Gets the source object name.</summary>
        [JsonPropertyOrder(2)]
        public string ObjectName { get; }

        /// <summary>Gets the recipe plan version.</summary>
        [JsonPropertyOrder(0)]
        public string PlanVersion { get; }

        /// <summary>Gets whether the run was read-only; this is always true.</summary>
        [JsonPropertyOrder(6)]
        public bool ReadOnly { get; }

        /// <summary>Gets the recipe name.</summary>
        [JsonPropertyOrder(1)]
        public string RecipeName { get; }

        /// <summary>Gets whether reading stopped at the configured record bound.</summary>
        [JsonPropertyOrder(5)]
        public bool ReachedRecordLimit { get; }

        /// <summary>Gets the source profile fingerprint.</summary>
        [JsonPropertyOrder(4)]
        public string SchemaFingerprint { get; }

        /// <summary>Gets the bounded schema sample; it contains counts only.</summary>
        [JsonPropertyOrder(8)]
        public SchemaSample SchemaSample { get; }

        /// <summary>Gets whether the source declared write permission; the run still read only.</summary>
        [JsonPropertyOrder(7)]
        public bool SourceAllowsWrite { get; }

        /// <summary>Gets the source adapter name.</summary>
        [JsonPropertyOrder(3)]
        public string SourceName { get; }

        /// <summary>Gets the record count examined.</summary>
        [JsonPropertyOrder(10)]
        public int TotalRecords { get; }

        /// <summary>Gets the machine-readable summary another recipe can take as its starting plan.</summary>
        [JsonPropertyOrder(11)]
        public DataHealthSummary Summary { get; }

        /// <summary>Serializes the report to JSON.</summary>
        /// <returns>Stable report JSON without raw values unless the caller explicitly opted out.</returns>
        public string ToJson()
        {
            return JsonSerializer.Serialize(this, SerializerOptions);
        }
    }

    /// <summary>Run limits and sample masking for a data health run.</summary>
    public sealed class DataHealthOptions
    {
        /// <summary>The default record bound.</summary>
        public const int DefaultMaxRecords = 100000;

        /// <summary>The default sample size per finding.</summary>
        public const int DefaultSampleLimit = 3;

        /// <summary>The largest sample size a caller may ask for.</summary>
        public const int MaximumSampleLimit = 20;

        /// <summary>Creates options with defaults: a bounded read, masked samples, three samples per finding and the MatchingConfiguration block bounds.</summary>
        public DataHealthOptions() : this(DefaultMaxRecords, false, DefaultSampleLimit, MatchingConfiguration.DefaultMaxCandidatesPerBlock, MatchingConfiguration.DefaultMaxComparisonsPerBlock)
        {
        }

        /// <summary>Creates options with the default per-block candidate and comparison caps.</summary>
        /// <param name="maxRecords">Read bound from 1 to <see cref="SchemaSampler.MaximumRecordBound"/>.</param>
        /// <param name="includeUnmaskedSamples">True only when the caller explicitly wants raw sample values.</param>
        /// <param name="sampleLimit">Sample count per finding from 0 to <see cref="MaximumSampleLimit"/>.</param>
        public DataHealthOptions(int maxRecords, bool includeUnmaskedSamples, int sampleLimit)
            : this(maxRecords, includeUnmaskedSamples, sampleLimit, MatchingConfiguration.DefaultMaxCandidatesPerBlock, MatchingConfiguration.DefaultMaxComparisonsPerBlock)
        {
        }

        /// <summary>Creates options.</summary>
        /// <param name="maxRecords">Read bound from 1 to <see cref="SchemaSampler.MaximumRecordBound"/>.</param>
        /// <param name="includeUnmaskedSamples">True only when the caller explicitly wants raw sample values.</param>
        /// <param name="sampleLimit">Sample count per finding from 0 to <see cref="MaximumSampleLimit"/>.</param>
        /// <param name="maxCandidatesPerBlock">Maximum candidates scored in one probable-duplicate block, greater than 0.</param>
        /// <param name="maxComparisonsPerBlock">Maximum pair comparisons scored in one probable-duplicate block, greater than 0.</param>
        public DataHealthOptions(int maxRecords, bool includeUnmaskedSamples, int sampleLimit, int maxCandidatesPerBlock, int maxComparisonsPerBlock)
        {
            if (maxRecords < 1 || maxRecords > SchemaSampler.MaximumRecordBound)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRecords), "The record bound must be from 1 to " + SchemaSampler.MaximumRecordBound + ".");
            }

            if (sampleLimit < 0 || sampleLimit > MaximumSampleLimit)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleLimit), "The sample limit must be from 0 to " + MaximumSampleLimit + ".");
            }

            if (maxCandidatesPerBlock < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxCandidatesPerBlock), "The per-block candidate bound must be greater than 0.");
            }

            if (maxComparisonsPerBlock < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxComparisonsPerBlock), "The per-block comparison bound must be greater than 0.");
            }

            IncludeUnmaskedSamples = includeUnmaskedSamples;
            MaxCandidatesPerBlock = maxCandidatesPerBlock;
            MaxComparisonsPerBlock = maxComparisonsPerBlock;
            MaxRecords = maxRecords;
            SampleLimit = sampleLimit;
        }

        /// <summary>Gets whether raw sample values are included; false by default.</summary>
        public bool IncludeUnmaskedSamples { get; }

        /// <summary>Gets the maximum candidates scored in one probable-duplicate block.</summary>
        public int MaxCandidatesPerBlock { get; }

        /// <summary>Gets the maximum pair comparisons scored in one probable-duplicate block.</summary>
        public int MaxComparisonsPerBlock { get; }

        /// <summary>Gets the record bound.</summary>
        public int MaxRecords { get; }

        /// <summary>Gets the sample count per finding.</summary>
        public int SampleLimit { get; }
    }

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
            List<DataMigration.MigrationRecord> records = new List<DataMigration.MigrationRecord>(rows.Count);
            Dictionary<string, int> indexById = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < rows.Count; i++)
            {
                string id = i.ToString(CultureInfo.InvariantCulture);
                records.Add(new DataMigration.MigrationRecord(id, rows[i]));
                indexById.Add(id, i);
            }

            List<MatchField<DataMigration.MigrationRecord>> fields = new List<MatchField<DataMigration.MigrationRecord>>(recipe.MatchFields!.Count);
            for (int i = 0; i < recipe.MatchFields.Count; i++)
            {
                DataHealthMatchField field = recipe.MatchFields[i];
                fields.Add(new MatchField<DataMigration.MigrationRecord>(field.Field, field.Weight, record => Get(record.Fields, field.Field)));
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
