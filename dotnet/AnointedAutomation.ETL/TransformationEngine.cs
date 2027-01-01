// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.RulesEngine;

namespace AnointedAutomation.ETL
{
    /// <summary>The working table state passed between steps: schema, spillable rows, field origins and producers.</summary>
    internal sealed class TableState : IDisposable
    {
        public TableState(DataSchema schema, RowStore rows, Dictionary<string, List<string>> origins, Dictionary<string, string> producers)
        {
            Schema = schema;
            Rows = rows;
            Origins = origins;
            Producers = producers;
        }

        public Dictionary<string, List<string>> Origins { get; }

        public Dictionary<string, string> Producers { get; }

        public RowStore Rows { get; }

        public DataSchema Schema { get; }

        public void Dispose()
        {
            Rows.Dispose();
        }
    }

    /// <summary>The outcome of one step: its output state, exact counts and any lookup issues.</summary>
    internal sealed class TransformationStepOutcome
    {
        public TransformationStepOutcome(TableState state, TransformationStepCount count, List<LookupIssue> issues)
        {
            State = state;
            Count = count;
            Issues = issues;
        }

        public TransformationStepCount Count { get; }

        public List<LookupIssue> Issues { get; }

        public TableState State { get; }
    }

    /// <summary>The inputs of one step execution.</summary>
    internal sealed class StepContext
    {
        public StepContext(
            TransformationStep step,
            int stepIndex,
            TableState input,
            Dictionary<string, TransformationTable> tables,
            TransformationOptions options,
            SpillDirectory spill,
            CancellationToken cancellationToken)
        {
            Step = step;
            StepIndex = stepIndex;
            Input = input;
            Tables = tables;
            Options = options;
            Spill = spill;
            CancellationToken = cancellationToken;
        }

        public CancellationToken CancellationToken { get; }

        public TableState Input { get; }

        public TransformationOptions Options { get; }

        public SpillDirectory Spill { get; }

        public TransformationStep Step { get; }

        public int StepIndex { get; }

        public Dictionary<string, TransformationTable> Tables { get; }
    }

    /// <summary>
    /// Provider-neutral typed transformation engine. It executes a versioned declarative recipe over rows and named
    /// tables, reusing DataMapper field mapping and converters, DataQuality normalizers, RulesEngine typed conditions
    /// and decimal aggregate semantics matching Reporting. Working stores spill to a protected local directory when they exceed the
    /// configured memory limit; every spill file is removed when the run ends, including after cancellation.
    /// </summary>
    public sealed class TransformationEngine
    {
        private const string AlreadyInSchemaSuffix = "' already exists in the schema.";
        private const string RowSuffix = "' row ";
        private const string StepPrefix = "Step '";
        private const string UnpivotPrefix = "Unpivot step '";

        private static readonly Dictionary<TransformationStepKind, Func<StepContext, TransformationStepOutcome>> StepHandlers = BuildStepHandlers();

        private static Dictionary<TransformationStepKind, Func<StepContext, TransformationStepOutcome>> BuildStepHandlers()
        {
            Dictionary<TransformationStepKind, Func<StepContext, TransformationStepOutcome>> handlers = new Dictionary<TransformationStepKind, Func<StepContext, TransformationStepOutcome>>();
            handlers[TransformationStepKind.Select] = context => ExecuteSelect(context.Step, context.StepIndex, context.Input, context.Options, context.Spill, context.CancellationToken);
            handlers[TransformationStepKind.Rename] = context => ExecuteRename(context.Step, context.StepIndex, context.Input, context.Options, context.Spill, context.CancellationToken);
            handlers[TransformationStepKind.Drop] = context => ExecuteDrop(context.Step, context.StepIndex, context.Input, context.Options, context.Spill, context.CancellationToken);
            handlers[TransformationStepKind.Filter] = context => ExecuteFilter(context.Step, context.StepIndex, context.Input, context.Options, context.Spill, context.CancellationToken);
            handlers[TransformationStepKind.Cast] = context => ExecuteCast(context.Step, context.StepIndex, context.Input, context.Options, context.Spill, context.CancellationToken);
            handlers[TransformationStepKind.Default] = context => ExecuteDefault(context.Step, context.StepIndex, context.Input, context.Options, context.Spill, context.CancellationToken);
            handlers[TransformationStepKind.Normalize] = context => TransformationNormalizeStep.Execute(context.Step, context.StepIndex, context.Input, context.Options, context.Spill, context.CancellationToken);
            handlers[TransformationStepKind.Split] = context => ExecuteSplit(context.Step, context.StepIndex, context.Input, context.Options, context.Spill, context.CancellationToken);
            handlers[TransformationStepKind.Concatenate] = context => ExecuteConcatenate(context.Step, context.StepIndex, context.Input, context.Options, context.Spill, context.CancellationToken);
            handlers[TransformationStepKind.Union] = context => ExecuteUnion(context.Step, context.StepIndex, context.Input, context.Tables, context.Options, context.Spill, context.CancellationToken);
            handlers[TransformationStepKind.Lookup] = context => TransformationJoiner.Execute(context.Step, context.StepIndex, context.Input, context.Tables, context.Options, context.Spill, context.CancellationToken);
            handlers[TransformationStepKind.Distinct] = context => ExecuteDistinct(context.Step, context.StepIndex, context.Input, context.Options, context.Spill, context.CancellationToken);
            handlers[TransformationStepKind.GroupAggregate] = context => TransformationGroupAggregateStep.Execute(context.Step, context.StepIndex, context.Input, context.Options, context.Spill, context.CancellationToken);
            handlers[TransformationStepKind.Pivot] = context => ExecutePivot(context.Step, context.StepIndex, context.Input, context.Options, context.Spill, context.CancellationToken);
            handlers[TransformationStepKind.Unpivot] = context => ExecuteUnpivot(context.Step, context.StepIndex, context.Input, context.Options, context.Spill, context.CancellationToken);
            handlers[TransformationStepKind.Sort] = context => ExecuteSort(context.Step, context.StepIndex, context.Input, context.Options, context.Spill, context.CancellationToken);
            return handlers;
        }

        /// <summary>Runs a recipe over the primary rows and named tables.</summary>
        /// <param name="recipe">Versioned declarative recipe.</param>
        /// <param name="rows">Primary input rows.</param>
        /// <param name="tables">Named tables for Union and Lookup steps; null when the recipe uses none.</param>
        /// <param name="options">Memory and expansion limits.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The deterministic result with rows, counts and lineage.</returns>
        public static Task<TransformationResult> RunAsync(
            TransformationRecipe recipe,
            IReadOnlyList<JsonObject> rows,
            IReadOnlyDictionary<string, TransformationTable>? tables,
            TransformationOptions options,
            CancellationToken cancellationToken)
        {
            ValidateArguments(recipe, rows, options);
            ValidateNamedTables(tables);
            Dictionary<string, TransformationTable> tableCopy = CopyTables(tables);
            List<JsonObject> rowCopy = CopyRows(rows);
            return Task.Run(() => Execute(recipe, rowCopy, tableCopy, options, cancellationToken), cancellationToken);
        }

        /// <summary>Runs a recipe that uses no named tables.</summary>
        /// <param name="recipe">Versioned declarative recipe.</param>
        /// <param name="rows">Primary input rows.</param>
        /// <param name="options">Memory and expansion limits.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The deterministic result with rows, counts and lineage.</returns>
        public static Task<TransformationResult> RunAsync(
            TransformationRecipe recipe,
            IReadOnlyList<JsonObject> rows,
            TransformationOptions options,
            CancellationToken cancellationToken)
        {
            return RunAsync(recipe, rows, null, options, cancellationToken);
        }

        /// <summary>Runs the recipe and returns the first declared rows plus full counts and lineage.</summary>
        /// <param name="recipe">Versioned declarative recipe.</param>
        /// <param name="rows">Primary input rows.</param>
        /// <param name="tables">Named tables for Union and Lookup steps; null when none are used.</param>
        /// <param name="options">Memory and expansion limits.</param>
        /// <param name="previewRows">Number of leading output rows to include; zero returns none.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The preview with full counts and lineage.</returns>
        public static async Task<TransformationPreview> PreviewAsync(
            TransformationRecipe recipe,
            IReadOnlyList<JsonObject> rows,
            IReadOnlyDictionary<string, TransformationTable>? tables,
            TransformationOptions options,
            int previewRows,
            CancellationToken cancellationToken)
        {
            if (previewRows < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(previewRows), "The preview row count must not be negative.");
            }

            TransformationResult result = await RunAsync(recipe, rows, tables, options, cancellationToken).ConfigureAwait(false);
            List<JsonObject> preview = new List<JsonObject>();
            int take = previewRows < result.Rows.Count ? previewRows : result.Rows.Count;
            for (int index = 0; index < take; index++)
            {
                preview.Add((JsonObject)result.Rows[index].DeepClone());
            }

            return new TransformationPreview(result, preview);
        }

        /// <summary>Runs the recipe and returns the first declared rows plus full counts and lineage, using no named tables.</summary>
        /// <param name="recipe">Versioned declarative recipe.</param>
        /// <param name="rows">Primary input rows.</param>
        /// <param name="options">Memory and expansion limits.</param>
        /// <param name="previewRows">Number of leading output rows to include; zero returns none.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The preview with full counts and lineage.</returns>
        public static Task<TransformationPreview> PreviewAsync(
            TransformationRecipe recipe,
            IReadOnlyList<JsonObject> rows,
            TransformationOptions options,
            int previewRows,
            CancellationToken cancellationToken)
        {
            return PreviewAsync(recipe, rows, null, options, previewRows, cancellationToken);
        }

        internal static DataSchema WithSchemaName(DataSchema schema, List<FieldSchema> fields)
        {
            return new DataSchema(schema.Name, fields);
        }

        internal static Dictionary<string, List<string>> CloneOrigins(Dictionary<string, List<string>> origins)
        {
            Dictionary<string, List<string>> copy = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, List<string>> pair in origins)
            {
                copy[pair.Key] = new List<string>(pair.Value);
            }

            return copy;
        }

        internal static Dictionary<string, string> CloneProducers(Dictionary<string, string> producers)
        {
            return new Dictionary<string, string>(producers, StringComparer.Ordinal);
        }

        internal static void ValidateRowsAgainstSchema(IReadOnlyList<JsonObject> rows, DataSchema schema, string owner)
        {
            for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                JsonObject row = rows[rowIndex];
                if (row == null)
                {
                    throw new TransformationException("Input of " + owner + " has a null row at index " + rowIndex + ".");
                }

                foreach (KeyValuePair<string, JsonNode?> property in row)
                {
                    ValidateRowProperty(schema, property, rowIndex, owner);
                }
            }
        }

        private static void ValidateRowProperty(DataSchema schema, KeyValuePair<string, JsonNode?> property, int rowIndex, string owner)
        {
            if (TransformationValues.FindField(schema, property.Key) == null)
            {
                throw new TransformationException("Input of " + owner + " row " + rowIndex + " has field '" + property.Key + "' which is not declared by schema '" + schema.Name + "'.");
            }
        }

        private static void ValidateArguments(TransformationRecipe recipe, IReadOnlyList<JsonObject> rows, TransformationOptions options)
        {
            if (recipe == null)
            {
                throw new ArgumentNullException(nameof(recipe));
            }

            if (rows == null)
            {
                throw new ArgumentNullException(nameof(rows));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            options.Validate();
            recipe.Validate();
            TransformationRecipe.ValidateSchemaFieldNames(recipe.SourceSchema!, "source schema");
        }

        private static void ValidateNamedTables(IReadOnlyDictionary<string, TransformationTable>? tables)
        {
            if (tables == null)
            {
                return;
            }

            foreach (KeyValuePair<string, TransformationTable> table in tables)
            {
                RequireNamedTable(table);
            }
        }

        private static void RequireNamedTable(KeyValuePair<string, TransformationTable> table)
        {
            if (string.IsNullOrWhiteSpace(table.Key))
            {
                throw new ArgumentException("A named table has an empty name.", nameof(table));
            }

            if (table.Value == null)
            {
                throw new ArgumentException("Named table '" + table.Key + "' is null.", nameof(table));
            }
        }

        private static Dictionary<string, TransformationTable> CopyTables(IReadOnlyDictionary<string, TransformationTable>? tables)
        {
            Dictionary<string, TransformationTable> copy = new Dictionary<string, TransformationTable>(StringComparer.Ordinal);
            if (tables == null)
            {
                return copy;
            }

            foreach (KeyValuePair<string, TransformationTable> table in tables)
            {
                copy.Add(table.Key, table.Value);
            }

            return copy;
        }

        private static List<JsonObject> CopyRows(IReadOnlyList<JsonObject> rows)
        {
            List<JsonObject> copy = new List<JsonObject>(rows.Count);
            for (int index = 0; index < rows.Count; index++)
            {
                JsonObject row = rows[index];
                if (row == null)
                {
                    throw new ArgumentException("The input rows contain a null entry at index " + index + ".", "rows");
                }

                copy.Add((JsonObject)row.DeepClone());
            }

            return copy;
        }

        private static TransformationResult Execute(
            TransformationRecipe recipe,
            List<JsonObject> rows,
            Dictionary<string, TransformationTable> tables,
            TransformationOptions options,
            CancellationToken cancellationToken)
        {
            string recipeHash = recipe.ComputeHash();
            DataSchema sourceSchema = recipe.SourceSchema!;
            ValidateInputs(rows, tables, sourceSchema);
            List<TransformationStepCount> stepCounts = new List<TransformationStepCount>();
            List<LookupIssue> lookupIssues = new List<LookupIssue>();
            using (SpillDirectory spill = new SpillDirectory(options.SpillDirectory))
            {
                RowStore initialRows = new RowStore(spill, options.MaxInMemoryRows);
                TableState? state = null;
                try
                {
                    for (int index = 0; index < rows.Count; index++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        initialRows.Add(rows[index]);
                    }

                    state = new TableState(sourceSchema, initialRows, CreateOrigins(sourceSchema), CreateProducers(sourceSchema));
                    for (int stepIndex = 0; stepIndex < recipe.Steps!.Count; stepIndex++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        TransformationStep step = recipe.Steps[stepIndex];
                        TransformationStepOutcome outcome = ExecuteStep(step, stepIndex, state, tables, options, spill, cancellationToken);
                        stepCounts.Add(outcome.Count);
                        lookupIssues.AddRange(outcome.Issues);
                        state.Dispose();
                        state = outcome.State;
                    }

                    ResultContext resultContext = new ResultContext(recipe, recipeHash, rows.Count, state, stepCounts, lookupIssues, spill);
                    return BuildResult(resultContext, cancellationToken);
                }
                finally
                {
                    if (state != null)
                    {
                        state.Dispose();
                    }
                }
            }
        }

        private static void ValidateInputs(List<JsonObject> rows, Dictionary<string, TransformationTable> tables, DataSchema sourceSchema)
        {
            ValidateRowsAgainstSchema(rows, sourceSchema, "the primary table");
            foreach (KeyValuePair<string, TransformationTable> table in tables)
            {
                TransformationRecipe.ValidateSchemaFieldNames(table.Value.Schema, "table '" + table.Key + "'");
                List<JsonObject> tableRows = new List<JsonObject>(table.Value.Rows);
                ValidateRowsAgainstSchema(tableRows, table.Value.Schema, "table '" + table.Key + "'");
            }
        }

        private static Dictionary<string, List<string>> CreateOrigins(DataSchema schema)
        {
            Dictionary<string, List<string>> origins = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            for (int index = 0; index < schema.Fields.Count; index++)
            {
                string fieldName = schema.Fields[index].Name;
                origins[fieldName] = new List<string> { fieldName };
            }

            return origins;
        }

        private static Dictionary<string, string> CreateProducers(DataSchema schema)
        {
            Dictionary<string, string> producers = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int index = 0; index < schema.Fields.Count; index++)
            {
                producers[schema.Fields[index].Name] = "source";
            }

            return producers;
        }

        private sealed class ResultContext
        {
            public ResultContext(
                TransformationRecipe recipe,
                string recipeHash,
                int inputRows,
                TableState state,
                List<TransformationStepCount> stepCounts,
                List<LookupIssue> lookupIssues,
                SpillDirectory spill)
            {
                Recipe = recipe;
                RecipeHash = recipeHash;
                InputRows = inputRows;
                State = state;
                StepCounts = stepCounts;
                LookupIssues = lookupIssues;
                Spill = spill;
            }

            public TransformationRecipe Recipe { get; }

            public string RecipeHash { get; }

            public int InputRows { get; }

            public TableState State { get; }

            public List<TransformationStepCount> StepCounts { get; }

            public List<LookupIssue> LookupIssues { get; }

            public SpillDirectory Spill { get; }
        }

        private static TransformationResult BuildResult(ResultContext context, CancellationToken cancellationToken)
        {
            List<JsonObject> outputRows = new List<JsonObject>(context.State.Rows.Count);
            foreach (JsonObject row in context.State.Rows.ReadRows(cancellationToken))
            {
                outputRows.Add(OrderRowBySchema(row, context.State.Schema));
            }

            List<FieldLineageEntry> lineage = BuildLineage(context.State);
            TransformationResult result = new TransformationResult(
                context.Recipe.Name,
                context.Recipe.PlanVersion,
                context.RecipeHash,
                context.State.Schema,
                outputRows,
                context.InputRows,
                context.StepCounts,
                lineage,
                context.LookupIssues,
                context.Spill.FilesCreated,
                context.Spill.FilesCreated > 0);
            context.State.Dispose();
            return result;
        }

        private static List<FieldLineageEntry> BuildLineage(TableState state)
        {
            List<FieldLineageEntry> lineage = new List<FieldLineageEntry>();
            for (int index = 0; index < state.Schema.Fields.Count; index++)
            {
                string fieldName = state.Schema.Fields[index].Name;
                List<string>? fieldOrigins;
                if (!state.Origins.TryGetValue(fieldName, out fieldOrigins))
                {
                    fieldOrigins = new List<string>();
                }

                string? producer;
                if (!state.Producers.TryGetValue(fieldName, out producer))
                {
                    producer = "source";
                }

                lineage.Add(new FieldLineageEntry(fieldName, fieldOrigins, producer));
            }

            return lineage;
        }

        private static JsonObject OrderRowBySchema(JsonObject row, DataSchema schema)
        {
            JsonObject ordered = new JsonObject();
            for (int index = 0; index < schema.Fields.Count; index++)
            {
                string fieldName = schema.Fields[index].Name;
                JsonNode? node;
                if (!row.TryGetPropertyValue(fieldName, out node))
                {
                    continue;
                }

                ordered[fieldName] = node == null ? null : node.DeepClone();
            }

            return ordered;
        }

        private static TransformationStepOutcome ExecuteStep(
            TransformationStep step,
            int stepIndex,
            TableState input,
            Dictionary<string, TransformationTable> tables,
            TransformationOptions options,
            SpillDirectory spill,
            CancellationToken cancellationToken)
        {
            Func<StepContext, TransformationStepOutcome>? handler;
            if (!StepHandlers.TryGetValue(step.Kind, out handler))
            {
                throw new TransformationException(StepPrefix + step.Name + "' has unsupported kind " + step.Kind + ".");
            }

            return handler(new StepContext(step, stepIndex, input, tables, options, spill, cancellationToken));
        }

        private sealed class ColumnMap
        {
            public ColumnMap(
                List<FieldSchema> outputFields,
                Dictionary<string, List<string>> origins,
                Dictionary<string, string> producers,
                List<FieldMapSpec> specs)
            {
                OutputFields = outputFields;
                Origins = origins;
                Producers = producers;
                Specs = specs;
            }

            public List<FieldSchema> OutputFields { get; }

            public Dictionary<string, List<string>> Origins { get; }

            public Dictionary<string, string> Producers { get; }

            public List<FieldMapSpec> Specs { get; }
        }

        private static TransformationStepOutcome ExecuteMapColumns(
            TransformationStep step,
            int stepIndex,
            TableState input,
            TransformationOptions options,
            SpillDirectory spill,
            CancellationToken cancellationToken,
            ColumnMap columns)
        {
            DataSchema outputSchema = WithSchemaName(input.Schema, columns.OutputFields);
            RowStore output = TransformationDataMapper.Map(input, columns.Specs, step.Name, spill, options, cancellationToken, out _);
            TransformationStepCount count = new TransformationStepCount(stepIndex, step.Name, step.Kind, input.Rows.Count, output.Count, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            return new TransformationStepOutcome(new TableState(outputSchema, output, columns.Origins, columns.Producers), count, new List<LookupIssue>());
        }

        private static TransformationStepOutcome ExecuteSelect(
            TransformationStep step,
            int stepIndex,
            TableState input,
            TransformationOptions options,
            SpillDirectory spill,
            CancellationToken cancellationToken)
        {
            List<string> selectFields = step.SelectFields!;
            List<FieldSchema> outputFields = new List<FieldSchema>(selectFields.Count);
            Dictionary<string, List<string>> origins = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            Dictionary<string, string> producers = new Dictionary<string, string>(StringComparer.Ordinal);
            List<FieldMapSpec> specs = new List<FieldMapSpec>(selectFields.Count);
            for (int index = 0; index < selectFields.Count; index++)
            {
                string fieldName = selectFields[index];
                FieldSchema field = TransformationValues.RequireField(input.Schema, fieldName, step.Name);
                outputFields.Add(field);
                origins[fieldName] = new List<string>(input.Origins[fieldName]);
                producers[fieldName] = input.Producers[fieldName];
                specs.Add(new FieldMapSpec(fieldName, fieldName, null, null));
            }

            return ExecuteMapColumns(step, stepIndex, input, options, spill, cancellationToken, new ColumnMap(outputFields, origins, producers, specs));
        }

        private static TransformationStepOutcome ExecuteRename(
            TransformationStep step,
            int stepIndex,
            TableState input,
            TransformationOptions options,
            SpillDirectory spill,
            CancellationToken cancellationToken)
        {
            Dictionary<string, string> renameMap = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int index = 0; index < step.RenameFields!.Count; index++)
            {
                FieldRename rename = step.RenameFields[index];
                TransformationValues.RequireField(input.Schema, rename.From, step.Name);
                renameMap[rename.From] = rename.To;
            }

            List<FieldSchema> outputFields = new List<FieldSchema>(input.Schema.Fields.Count);
            HashSet<string> outputNames = new HashSet<string>(StringComparer.Ordinal);
            Dictionary<string, List<string>> origins = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            Dictionary<string, string> producers = new Dictionary<string, string>(StringComparer.Ordinal);
            List<FieldMapSpec> specs = new List<FieldMapSpec>(input.Schema.Fields.Count);
            for (int index = 0; index < input.Schema.Fields.Count; index++)
            {
                FieldSchema field = input.Schema.Fields[index];
                bool renamed = renameMap.ContainsKey(field.Name);
                string targetName = renamed ? renameMap[field.Name] : field.Name;
                if (!outputNames.Add(targetName))
                {
                    throw new TransformationException(StepPrefix + step.Name + "' renames field '" + field.Name + "' to '" + targetName + "', which collides with another output field.");
                }

                outputFields.Add(new FieldSchema(targetName, field.Type, field.Required, field.Scale));
                origins[targetName] = new List<string>(input.Origins[field.Name]);
                producers[targetName] = renamed ? step.Name : input.Producers[field.Name];
                specs.Add(new FieldMapSpec(field.Name, targetName, null, null));
            }

            return ExecuteMapColumns(step, stepIndex, input, options, spill, cancellationToken, new ColumnMap(outputFields, origins, producers, specs));
        }

        private static TransformationStepOutcome ExecuteDrop(
            TransformationStep step,
            int stepIndex,
            TableState input,
            TransformationOptions options,
            SpillDirectory spill,
            CancellationToken cancellationToken)
        {
            HashSet<string> dropped = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < step.DropFields!.Count; index++)
            {
                string fieldName = step.DropFields[index];
                TransformationValues.RequireField(input.Schema, fieldName, step.Name);
                dropped.Add(fieldName);
            }

            List<FieldSchema> outputFields = new List<FieldSchema>();
            Dictionary<string, List<string>> origins = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            Dictionary<string, string> producers = new Dictionary<string, string>(StringComparer.Ordinal);
            List<FieldMapSpec> specs = new List<FieldMapSpec>();
            for (int index = 0; index < input.Schema.Fields.Count; index++)
            {
                FieldSchema field = input.Schema.Fields[index];
                if (dropped.Contains(field.Name))
                {
                    continue;
                }

                outputFields.Add(field);
                origins[field.Name] = new List<string>(input.Origins[field.Name]);
                producers[field.Name] = input.Producers[field.Name];
                specs.Add(new FieldMapSpec(field.Name, field.Name, null, null));
            }

            if (outputFields.Count == 0)
            {
                throw new TransformationException(StepPrefix + step.Name + "' drops every field; a table must keep at least one field.");
            }

            return ExecuteMapColumns(step, stepIndex, input, options, spill, cancellationToken, new ColumnMap(outputFields, origins, producers, specs));
        }

        private sealed class FilterCounters
        {
            public int Filtered;

            public int Indeterminate;
        }

        private static TransformationStepOutcome ExecuteFilter(
            TransformationStep step,
            int stepIndex,
            TableState input,
            TransformationOptions options,
            SpillDirectory spill,
            CancellationToken cancellationToken)
        {
            CompiledCondition condition = CompiledCondition.Compile(step.Condition!, input.Schema, step.Name);
            RowStore output = new RowStore(spill, options.MaxInMemoryRows);
            FilterCounters counters = new FilterCounters();
            int rowIndex = 0;
            foreach (JsonObject row in input.Rows.ReadRows(cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                RuleResult result = condition.Evaluate(row);
                ApplyFilterResult(step, result, row, rowIndex, output, counters);
                rowIndex++;
            }

            Dictionary<string, List<string>> origins = CloneOrigins(input.Origins);
            Dictionary<string, string> producers = CloneProducers(input.Producers);
            TransformationStepCount count = new TransformationStepCount(stepIndex, step.Name, step.Kind, input.Rows.Count, output.Count, counters.Filtered, counters.Indeterminate, 0, 0, 0, 0, 0, 0, 0);
            return new TransformationStepOutcome(new TableState(input.Schema, output, origins, producers), count, new List<LookupIssue>());
        }

        private static void ApplyFilterResult(TransformationStep step, RuleResult result, JsonObject row, int rowIndex, RowStore output, FilterCounters counters)
        {
            if (result.Decision == RuleDecision.True)
            {
                output.Add(row);
                return;
            }

            if (result.Decision == RuleDecision.False)
            {
                counters.Filtered++;
                return;
            }

            counters.Indeterminate++;
            ApplyIndeterminatePolicy(step, result, row, rowIndex, output, counters);
        }

        private static void ApplyIndeterminatePolicy(TransformationStep step, RuleResult result, JsonObject row, int rowIndex, RowStore output, FilterCounters counters)
        {
            if (step.IndeterminatePolicy == FilterIndeterminatePolicy.Include)
            {
                output.Add(row);
                return;
            }

            if (step.IndeterminatePolicy == FilterIndeterminatePolicy.Exclude)
            {
                counters.Filtered++;
                return;
            }

            string problemCode = result.Problems.Count > 0 ? result.Problems[0].Code : "indeterminate";
            string problemFact = result.Problems.Count > 0 ? result.Problems[0].FactName : "condition";
            throw new TransformationException("Filter step '" + step.Name + "' could not decide row " + rowIndex + ": " + problemCode + " for fact '" + problemFact + "'.");
        }

        private static TransformationStepOutcome ExecuteCast(
            TransformationStep step,
            int stepIndex,
            TableState input,
            TransformationOptions options,
            SpillDirectory spill,
            CancellationToken cancellationToken)
        {
            string fieldName = step.SourceField!;
            TransformationValues.RequireField(input.Schema, fieldName, step.Name);
            List<FieldSchema> outputFields = new List<FieldSchema>(input.Schema.Fields.Count);
            List<FieldMapSpec> specs = new List<FieldMapSpec>(input.Schema.Fields.Count);
            for (int index = 0; index < input.Schema.Fields.Count; index++)
            {
                FieldSchema field = input.Schema.Fields[index];
                if (string.Equals(field.Name, fieldName, StringComparison.Ordinal))
                {
                    outputFields.Add(new FieldSchema(field.Name, step.TargetType, field.Required, step.TargetScale));
                    specs.Add(new FieldMapSpec(field.Name, field.Name, new TransformationCastConverter(step.TargetType, step.TargetScale, fieldName, step.Name), null));
                }
                else
                {
                    outputFields.Add(field);
                    specs.Add(new FieldMapSpec(field.Name, field.Name, null, null));
                }
            }

            DataSchema outputSchema = WithSchemaName(input.Schema, outputFields);
            int changed;
            RowStore output = TransformationDataMapper.Map(input, specs, step.Name, spill, options, cancellationToken, out changed);
            return CompleteSingleField(step, stepIndex, input, outputSchema, output, fieldName, changed);
        }

        private static TransformationStepOutcome CompleteSingleField(
            TransformationStep step,
            int stepIndex,
            TableState input,
            DataSchema outputSchema,
            RowStore output,
            string fieldName,
            int changed)
        {
            Dictionary<string, List<string>> origins = CloneOrigins(input.Origins);
            Dictionary<string, string> producers = CloneProducers(input.Producers);
            producers[fieldName] = step.Name;
            TransformationStepCount count = new TransformationStepCount(stepIndex, step.Name, step.Kind, input.Rows.Count, output.Count, 0, 0, 0, 0, 0, 0, 0, 0, changed);
            return new TransformationStepOutcome(new TableState(outputSchema, output, origins, producers), count, new List<LookupIssue>());
        }

        private static TransformationStepOutcome ExecuteDefault(
            TransformationStep step,
            int stepIndex,
            TableState input,
            TransformationOptions options,
            SpillDirectory spill,
            CancellationToken cancellationToken)
        {
            string fieldName = step.SourceField!;
            FieldSchema field = TransformationValues.RequireField(input.Schema, fieldName, step.Name);
            TransformationValues.ValidateDefaultValue(step.DefaultValue!, field, step.Name);
            RowStore output = new RowStore(spill, options.MaxInMemoryRows);
            int applied = 0;
            foreach (JsonObject row in input.Rows.ReadRows(cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                JsonNode? node;
                bool present = row.TryGetPropertyValue(fieldName, out node);
                bool applyMissing = !present && step.ApplyToMissing;
                bool applyNull = present && node == null && step.ApplyToNull;
                if (!applyMissing && !applyNull)
                {
                    output.Add(row);
                }
                else
                {
                    JsonObject copy = (JsonObject)row.DeepClone();
                    copy[fieldName] = step.DefaultValue!.DeepClone();
                    output.Add(copy);
                    applied++;
                }
            }

            return CompleteSingleField(step, stepIndex, input, input.Schema, output, fieldName, applied);
        }

        private static TransformationStepOutcome ExecuteSplit(
            TransformationStep step,
            int stepIndex,
            TableState input,
            TransformationOptions options,
            SpillDirectory spill,
            CancellationToken cancellationToken)
        {
            string fieldName = step.SourceField!;
            FieldSchema field = TransformationValues.RequireField(input.Schema, fieldName, step.Name);
            if (field.Type != FieldType.String)
            {
                throw new TransformationException("Split step '" + step.Name + "' requires a String field; '" + fieldName + "' is " + field.Type + ".");
            }

            List<FieldSchema> outputFields = new List<FieldSchema>(input.Schema.Fields);
            Dictionary<string, List<string>> origins = CloneOrigins(input.Origins);
            Dictionary<string, string> producers = CloneProducers(input.Producers);
            List<string> targets = step.TargetFields!;
            for (int index = 0; index < targets.Count; index++)
            {
                string target = targets[index];
                if (TransformationValues.FindField(input.Schema, target) != null)
                {
                    throw new TransformationException("Split step '" + step.Name + "' target field '" + target + AlreadyInSchemaSuffix);
                }

                outputFields.Add(new FieldSchema(target, FieldType.String, false, null));
                origins[target] = new List<string>(input.Origins[fieldName]);
                producers[target] = step.Name;
            }

            DataSchema outputSchema = WithSchemaName(input.Schema, outputFields);
            RowStore output = new RowStore(spill, options.MaxInMemoryRows);
            int changed = 0;
            int rowIndex = 0;
            string[] delimiters = new string[] { step.Delimiter! };
            foreach (JsonObject row in input.Rows.ReadRows(cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                JsonObject copy;
                bool rowChanged = SplitRow(step, fieldName, targets, row, rowIndex, delimiters, out copy);
                output.Add(copy);
                if (rowChanged)
                {
                    changed++;
                }

                rowIndex++;
            }

            TransformationStepCount count = new TransformationStepCount(stepIndex, step.Name, step.Kind, input.Rows.Count, output.Count, 0, 0, 0, 0, 0, 0, 0, 0, changed);
            return new TransformationStepOutcome(new TableState(outputSchema, output, origins, producers), count, new List<LookupIssue>());
        }

        private static bool SplitRow(TransformationStep step, string fieldName, List<string> targets, JsonObject row, int rowIndex, string[] delimiters, out JsonObject copy)
        {
            JsonNode? node;
            bool present = row.TryGetPropertyValue(fieldName, out node);
            copy = (JsonObject)row.DeepClone();
            if (!present)
            {
                return false;
            }

            if (node == null)
            {
                for (int index = 0; index < targets.Count; index++)
                {
                    copy[targets[index]] = null;
                }

                return true;
            }

            return SplitText(step, fieldName, targets, node.GetValue<string>(), rowIndex, delimiters, copy);
        }

        private static bool SplitText(TransformationStep step, string fieldName, List<string> targets, string text, int rowIndex, string[] delimiters, JsonObject copy)
        {
            string[] parts = text.Split(delimiters, StringSplitOptions.None);
            if (parts.Length > targets.Count)
            {
                throw new TransformationException("Split step '" + step.Name + "' row " + rowIndex + " field '" + fieldName + "' has more parts than the declared " + targets.Count + " target fields.");
            }

            int assigned = parts.Length < targets.Count ? parts.Length : targets.Count;
            for (int index = 0; index < assigned; index++)
            {
                copy[targets[index]] = JsonValue.Create(parts[index]);
            }

            return true;
        }

        private static TransformationStepOutcome ExecuteConcatenate(
            TransformationStep step,
            int stepIndex,
            TableState input,
            TransformationOptions options,
            SpillDirectory spill,
            CancellationToken cancellationToken)
        {
            string targetField = step.TargetField!;
            if (TransformationValues.FindField(input.Schema, targetField) != null)
            {
                throw new TransformationException("Concatenate step '" + step.Name + "' target field '" + targetField + AlreadyInSchemaSuffix);
            }

            List<string> sourceFields = step.SourceFields!;
            ValidateConcatenateSources(step, input.Schema, sourceFields);
            List<FieldSchema> outputFields = new List<FieldSchema>(input.Schema.Fields);
            outputFields.Add(new FieldSchema(targetField, FieldType.String, false, null));
            Dictionary<string, List<string>> origins = CloneOrigins(input.Origins);
            origins[targetField] = CollectOrigins(input.Origins, sourceFields);
            Dictionary<string, string> producers = CloneProducers(input.Producers);
            producers[targetField] = step.Name;
            DataSchema outputSchema = WithSchemaName(input.Schema, outputFields);
            RowStore output = new RowStore(spill, options.MaxInMemoryRows);
            int rowIndex = 0;
            foreach (JsonObject row in input.Rows.ReadRows(cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                output.Add(ConcatenateRow(step, sourceFields, targetField, row, rowIndex));
                rowIndex++;
            }

            TransformationStepCount count = new TransformationStepCount(stepIndex, step.Name, step.Kind, input.Rows.Count, output.Count, 0, 0, 0, 0, 0, 0, 0, 0, output.Count);
            return new TransformationStepOutcome(new TableState(outputSchema, output, origins, producers), count, new List<LookupIssue>());
        }

        private static void ValidateConcatenateSources(TransformationStep step, DataSchema schema, List<string> sourceFields)
        {
            for (int index = 0; index < sourceFields.Count; index++)
            {
                FieldSchema sourceField = TransformationValues.RequireField(schema, sourceFields[index], step.Name);
                if (sourceField.Type != FieldType.String)
                {
                    throw new TransformationException("Concatenate step '" + step.Name + "' requires String source field '" + sourceFields[index] + "'; it is " + sourceField.Type + ".");
                }
            }
        }

        private static List<string> CollectOrigins(Dictionary<string, List<string>> origins, List<string> fields)
        {
            List<string> collected = new List<string>();
            for (int index = 0; index < fields.Count; index++)
            {
                List<string> fieldOrigins = origins[fields[index]];
                for (int originIndex = 0; originIndex < fieldOrigins.Count; originIndex++)
                {
                    if (!collected.Contains(fieldOrigins[originIndex]))
                    {
                        collected.Add(fieldOrigins[originIndex]);
                    }
                }
            }

            return collected;
        }

        private static JsonObject ConcatenateRow(TransformationStep step, List<string> sourceFields, string targetField, JsonObject row, int rowIndex)
        {
            string[] parts = new string[sourceFields.Count];
            for (int index = 0; index < sourceFields.Count; index++)
            {
                JsonNode? node;
                bool present = row.TryGetPropertyValue(sourceFields[index], out node);
                parts[index] = ConcatenatePart(step, sourceFields[index], node, present, rowIndex);
            }

            JsonObject copy = (JsonObject)row.DeepClone();
            copy[targetField] = JsonValue.Create(string.Join(step.Separator!, parts));
            return copy;
        }

        private static string ConcatenatePart(TransformationStep step, string fieldName, JsonNode? node, bool present, int rowIndex)
        {
            if (!present || node == null)
            {
                if (step.NullHandling == ConcatenateNullHandling.Fail)
                {
                    throw new TransformationException("Concatenate step '" + step.Name + RowSuffix + rowIndex + " field '" + fieldName + "' is missing or null.");
                }

                return string.Empty;
            }

            return node.GetValue<string>();
        }

        private sealed class UnionPlan
        {
            public UnionPlan(DataSchema outputSchema, Dictionary<string, List<string>> origins, Dictionary<string, string> producers, List<FieldSchema> outputFields)
            {
                OutputSchema = outputSchema;
                Origins = origins;
                Producers = producers;
                OutputFields = outputFields;
            }

            public Dictionary<string, List<string>> Origins { get; }

            public List<FieldSchema> OutputFields { get; }

            public DataSchema OutputSchema { get; }

            public Dictionary<string, string> Producers { get; }
        }

        private static TransformationStepOutcome ExecuteUnion(
            TransformationStep step,
            int stepIndex,
            TableState input,
            Dictionary<string, TransformationTable> tables,
            TransformationOptions options,
            SpillDirectory spill,
            CancellationToken cancellationToken)
        {
            TransformationTable? unionTable;
            if (!tables.TryGetValue(step.TableName!, out unionTable))
            {
                throw new TransformationException("Union step '" + step.Name + "' names table '" + step.TableName + "', which was not supplied.");
            }

            UnionPlan plan = BuildUnionPlan(step, input, unionTable);
            RowStore output = new RowStore(spill, options.MaxInMemoryRows);
            foreach (JsonObject row in input.Rows.ReadRows(cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                output.Add(row);
            }

            AppendUnionRows(unionTable, plan, output, cancellationToken);
            if (output.Count > options.MaxExpansionRows)
            {
                throw new TransformationLimitExceededException("Union step '" + step.Name + "' produced " + output.Count + " rows, which exceeds MaxExpansionRows " + options.MaxExpansionRows + ".");
            }

            TransformationStepCount count = new TransformationStepCount(stepIndex, step.Name, step.Kind, input.Rows.Count + unionTable.Rows.Count, output.Count, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            return new TransformationStepOutcome(new TableState(plan.OutputSchema, output, plan.Origins, plan.Producers), count, new List<LookupIssue>());
        }

        private static UnionPlan BuildUnionPlan(TransformationStep step, TableState input, TransformationTable unionTable)
        {
            List<FieldSchema> outputFields = new List<FieldSchema>(input.Schema.Fields.Count);
            for (int index = 0; index < input.Schema.Fields.Count; index++)
            {
                FieldSchema field = input.Schema.Fields[index];
                FieldSchema? rightField = TransformationValues.FindField(unionTable.Schema, field.Name);
                if (rightField != null)
                {
                    RequireSameFieldType(field, rightField, step.Name, "Union");
                }

                outputFields.Add(new FieldSchema(field.Name, field.Type, false, field.Scale));
            }

            Dictionary<string, List<string>> origins = CloneOrigins(input.Origins);
            Dictionary<string, string> producers = CloneProducers(input.Producers);
            for (int index = 0; index < unionTable.Schema.Fields.Count; index++)
            {
                FieldSchema rightField = unionTable.Schema.Fields[index];
                if (TransformationValues.FindField(input.Schema, rightField.Name) != null)
                {
                    continue;
                }

                outputFields.Add(new FieldSchema(rightField.Name, rightField.Type, false, rightField.Scale));
                origins[rightField.Name] = new List<string> { step.TableName + "." + rightField.Name };
                producers[rightField.Name] = step.Name;
            }

            DataSchema outputSchema = WithSchemaName(input.Schema, outputFields);
            return new UnionPlan(outputSchema, origins, producers, outputFields);
        }

        private static void AppendUnionRows(TransformationTable unionTable, UnionPlan plan, RowStore output, CancellationToken cancellationToken)
        {
            for (int rowIndex = 0; rowIndex < unionTable.Rows.Count; rowIndex++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                JsonObject copy = new JsonObject();
                AppendUnionRow(unionTable.Rows[rowIndex], plan.OutputFields, copy);
                output.Add(copy);
            }
        }

        private static void AppendUnionRow(JsonObject row, List<FieldSchema> outputFields, JsonObject copy)
        {
            for (int fieldIndex = 0; fieldIndex < outputFields.Count; fieldIndex++)
            {
                string fieldName = outputFields[fieldIndex].Name;
                JsonNode? node;
                if (row.TryGetPropertyValue(fieldName, out node))
                {
                    copy[fieldName] = node == null ? null : node.DeepClone();
                }
            }
        }

        internal static void RequireSameFieldType(FieldSchema left, FieldSchema right, string stepName, string context)
        {
            if (left.Type != right.Type || left.Scale != right.Scale)
            {
                throw new TransformationException(context + " step '" + stepName + "' field '" + left.Name + "' has type " + left.Type + (left.Scale.HasValue ? "(" + left.Scale.Value.ToString(CultureInfo.InvariantCulture) + ")" : string.Empty)
                    + " on one side and " + right.Type + (right.Scale.HasValue ? "(" + right.Scale.Value.ToString(CultureInfo.InvariantCulture) + ")" : string.Empty) + " on the other.");
            }
        }

        private static TransformationStepOutcome ExecuteDistinct(
            TransformationStep step,
            int stepIndex,
            TableState input,
            TransformationOptions options,
            SpillDirectory spill,
            CancellationToken cancellationToken)
        {
            List<string> keyFields = ResolveDistinctFields(step, input.Schema);
            RowStore output = new RowStore(spill, options.MaxInMemoryRows);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            int removed = 0;
            foreach (JsonObject row in input.Rows.ReadRows(cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                string key = TransformationValues.BuildDistinctKey(row, keyFields);
                if (seen.Add(key))
                {
                    output.Add(row);
                }
                else
                {
                    removed++;
                }
            }

            Dictionary<string, List<string>> origins = CloneOrigins(input.Origins);
            Dictionary<string, string> producers = CloneProducers(input.Producers);
            TransformationStepCount count = new TransformationStepCount(stepIndex, step.Name, step.Kind, input.Rows.Count, output.Count, 0, 0, removed, 0, 0, 0, 0, 0, 0);
            return new TransformationStepOutcome(new TableState(input.Schema, output, origins, producers), count, new List<LookupIssue>());
        }

        private static List<string> ResolveDistinctFields(TransformationStep step, DataSchema schema)
        {
            List<string> keyFields = new List<string>();
            if (step.DistinctFields == null || step.DistinctFields.Count == 0)
            {
                for (int index = 0; index < schema.Fields.Count; index++)
                {
                    keyFields.Add(schema.Fields[index].Name);
                }

                return keyFields;
            }

            for (int index = 0; index < step.DistinctFields.Count; index++)
            {
                TransformationValues.RequireField(schema, step.DistinctFields[index], step.Name);
                keyFields.Add(step.DistinctFields[index]);
            }

            return keyFields;
        }

        private sealed class PivotPlan
        {
            public List<string> KeyFields = new List<string>();

            public Dictionary<string, List<string>> Origins = new Dictionary<string, List<string>>(StringComparer.Ordinal);

            public List<FieldSchema> OutputFields = new List<FieldSchema>();

            public Dictionary<string, string> Producers = new Dictionary<string, string>(StringComparer.Ordinal);

            public Dictionary<string, string> ValueToTarget = new Dictionary<string, string>(StringComparer.Ordinal);
        }

        private sealed class PivotState
        {
            public List<string> KeyOrder = new List<string>();

            public Dictionary<string, JsonObject> RowsByKey = new Dictionary<string, JsonObject>(StringComparer.Ordinal);

            public Dictionary<string, HashSet<string>> SeenCells = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        }

        private sealed class PivotContext
        {
            public PivotContext(
                TransformationStep step,
                List<string> keyFields,
                FieldSchema pivotFieldSchema,
                FieldSchema valueFieldSchema,
                PivotPlan plan,
                PivotState state)
            {
                Step = step;
                KeyFields = keyFields;
                PivotFieldSchema = pivotFieldSchema;
                ValueFieldSchema = valueFieldSchema;
                Plan = plan;
                State = state;
            }

            public TransformationStep Step { get; }

            public List<string> KeyFields { get; }

            public FieldSchema PivotFieldSchema { get; }

            public FieldSchema ValueFieldSchema { get; }

            public PivotPlan Plan { get; }

            public PivotState State { get; }
        }

        private static TransformationStepOutcome ExecutePivot(
            TransformationStep step,
            int stepIndex,
            TableState input,
            TransformationOptions options,
            SpillDirectory spill,
            CancellationToken cancellationToken)
        {
            List<string> keyFields = step.KeyFields!;
            for (int index = 0; index < keyFields.Count; index++)
            {
                TransformationValues.RequireField(input.Schema, keyFields[index], step.Name);
            }

            FieldSchema pivotFieldSchema = TransformationValues.RequireField(input.Schema, step.PivotField!, step.Name);
            FieldSchema valueFieldSchema = TransformationValues.RequireField(input.Schema, step.ValueField!, step.Name);
            PivotPlan plan = BuildPivotPlan(step, input, keyFields, valueFieldSchema);
            PivotState state = new PivotState();
            PivotContext pivot = new PivotContext(step, keyFields, pivotFieldSchema, valueFieldSchema, plan, state);
            int rowIndex = 0;
            foreach (JsonObject row in input.Rows.ReadRows(cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                ProcessPivotRow(pivot, row, rowIndex);
                rowIndex++;
            }

            RowStore output = new RowStore(spill, options.MaxInMemoryRows);
            for (int index = 0; index < state.KeyOrder.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                output.Add(state.RowsByKey[state.KeyOrder[index]]);
            }

            DataSchema outputSchema = WithSchemaName(input.Schema, plan.OutputFields);
            TransformationStepCount count = new TransformationStepCount(stepIndex, step.Name, step.Kind, input.Rows.Count, output.Count, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            return new TransformationStepOutcome(new TableState(outputSchema, output, plan.Origins, plan.Producers), count, new List<LookupIssue>());
        }

        private static PivotPlan BuildPivotPlan(TransformationStep step, TableState input, List<string> keyFields, FieldSchema valueFieldSchema)
        {
            PivotPlan plan = new PivotPlan();
            plan.KeyFields.AddRange(keyFields);
            for (int index = 0; index < keyFields.Count; index++)
            {
                FieldSchema field = TransformationValues.RequireField(input.Schema, keyFields[index], step.Name);
                plan.OutputFields.Add(field);
                plan.Origins[field.Name] = new List<string>(input.Origins[field.Name]);
                plan.Producers[field.Name] = input.Producers[field.Name];
            }

            for (int index = 0; index < step.PivotColumns!.Count; index++)
            {
                PivotColumnSpec column = step.PivotColumns[index];
                plan.OutputFields.Add(new FieldSchema(column.TargetField, valueFieldSchema.Type, false, valueFieldSchema.Scale));
                plan.ValueToTarget[column.Value] = column.TargetField;
                plan.Origins[column.TargetField] = new List<string>(input.Origins[valueFieldSchema.Name]);
                plan.Producers[column.TargetField] = step.Name;
            }

            return plan;
        }

        private static void ProcessPivotRow(PivotContext context, JsonObject row, int rowIndex)
        {
            string key = TransformationValues.BuildDistinctKey(row, context.KeyFields);
            JsonObject outputRow = GetOrCreatePivotRow(row, key, context.KeyFields, context.State);
            ApplyPivotCell(context, row, rowIndex, key, outputRow);
        }

        private static JsonObject GetOrCreatePivotRow(JsonObject row, string key, List<string> keyFields, PivotState state)
        {
            JsonObject? existing;
            if (state.RowsByKey.TryGetValue(key, out existing))
            {
                return existing;
            }

            JsonObject created = new JsonObject();
            for (int index = 0; index < keyFields.Count; index++)
            {
                string keyField = keyFields[index];
                JsonNode? keyNode;
                if (row.TryGetPropertyValue(keyField, out keyNode))
                {
                    created[keyField] = keyNode == null ? null : keyNode.DeepClone();
                }
            }

            state.RowsByKey[key] = created;
            state.SeenCells[key] = new HashSet<string>(StringComparer.Ordinal);
            state.KeyOrder.Add(key);
            return created;
        }

        private static void ApplyPivotCell(PivotContext context, JsonObject row, int rowIndex, string key, JsonObject outputRow)
        {
            TransformationStep step = context.Step;
            FieldSchema pivotFieldSchema = context.PivotFieldSchema;
            FieldSchema valueFieldSchema = context.ValueFieldSchema;
            PivotPlan plan = context.Plan;
            PivotState state = context.State;
            JsonNode? pivotNode;
            if (!row.TryGetPropertyValue(pivotFieldSchema.Name, out pivotNode) || pivotNode == null)
            {
                throw new TransformationException("Pivot step '" + step.Name + RowSuffix + rowIndex + " field '" + pivotFieldSchema.Name + "' is missing or null.");
            }

            string? pivotText = TransformationValues.CanonicalScalarText(pivotNode);
            if (pivotText == null || !plan.ValueToTarget.ContainsKey(pivotText))
            {
                throw new TransformationException("Pivot step '" + step.Name + RowSuffix + rowIndex + " has a pivot value for field '" + pivotFieldSchema.Name + "' that is not declared in PivotColumns.");
            }

            if (!state.SeenCells[key].Add(pivotText))
            {
                throw new TransformationException("Pivot step '" + step.Name + RowSuffix + rowIndex + " repeats the pivot cell for field '" + pivotFieldSchema.Name + "' and the same key.");
            }

            JsonNode? valueNode;
            if (row.TryGetPropertyValue(valueFieldSchema.Name, out valueNode))
            {
                outputRow[plan.ValueToTarget[pivotText]] = valueNode == null ? null : valueNode.DeepClone();
            }
        }

        private sealed class UnpivotPlan
        {
            public Dictionary<string, List<string>> Origins = new Dictionary<string, List<string>>(StringComparer.Ordinal);

            public List<FieldSchema> OutputFields = new List<FieldSchema>();

            public Dictionary<string, string> Producers = new Dictionary<string, string>(StringComparer.Ordinal);
        }

        private static TransformationStepOutcome ExecuteUnpivot(
            TransformationStep step,
            int stepIndex,
            TableState input,
            TransformationOptions options,
            SpillDirectory spill,
            CancellationToken cancellationToken)
        {
            List<string> keyFields = step.KeyFields!;
            for (int index = 0; index < keyFields.Count; index++)
            {
                TransformationValues.RequireField(input.Schema, keyFields[index], step.Name);
            }

            List<string> valueFields = step.ValueFields!;
            FieldSchema firstValueField = ValidateUnpivotValues(step, input.Schema, valueFields);
            ValidateUnpivotNames(step, input.Schema);
            UnpivotPlan plan = BuildUnpivotPlan(step, input, keyFields, valueFields, firstValueField);
            DataSchema outputSchema = WithSchemaName(input.Schema, plan.OutputFields);
            RowStore output = new RowStore(spill, options.MaxInMemoryRows);
            foreach (JsonObject row in input.Rows.ReadRows(cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                AppendUnpivotRow(row, keyFields, valueFields, step, output);
            }

            if (output.Count > options.MaxExpansionRows)
            {
                throw new TransformationLimitExceededException(UnpivotPrefix + step.Name + "' produced " + output.Count + " rows, which exceeds MaxExpansionRows " + options.MaxExpansionRows + ".");
            }

            TransformationStepCount count = new TransformationStepCount(stepIndex, step.Name, step.Kind, input.Rows.Count, output.Count, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            return new TransformationStepOutcome(new TableState(outputSchema, output, plan.Origins, plan.Producers), count, new List<LookupIssue>());
        }

        private static FieldSchema ValidateUnpivotValues(TransformationStep step, DataSchema schema, List<string> valueFields)
        {
            FieldSchema firstValueField = TransformationValues.RequireField(schema, valueFields[0], step.Name);
            for (int index = 1; index < valueFields.Count; index++)
            {
                FieldSchema field = TransformationValues.RequireField(schema, valueFields[index], step.Name);
                RequireSameFieldType(firstValueField, field, step.Name, "Unpivot");
            }

            return firstValueField;
        }

        private static void ValidateUnpivotNames(TransformationStep step, DataSchema schema)
        {
            if (TransformationValues.FindField(schema, step.TargetField!) != null)
            {
                throw new TransformationException(UnpivotPrefix + step.Name + "' name field '" + step.TargetField + AlreadyInSchemaSuffix);
            }

            if (string.Equals(step.TargetField, step.ValueField, StringComparison.Ordinal))
            {
                throw new TransformationException(UnpivotPrefix + step.Name + "' name field and value field must differ.");
            }

            if (TransformationValues.FindField(schema, step.ValueField!) != null)
            {
                throw new TransformationException(UnpivotPrefix + step.Name + "' value field '" + step.ValueField + AlreadyInSchemaSuffix);
            }
        }

        private static UnpivotPlan BuildUnpivotPlan(TransformationStep step, TableState input, List<string> keyFields, List<string> valueFields, FieldSchema firstValueField)
        {
            UnpivotPlan plan = new UnpivotPlan();
            for (int index = 0; index < keyFields.Count; index++)
            {
                FieldSchema field = TransformationValues.RequireField(input.Schema, keyFields[index], step.Name);
                plan.OutputFields.Add(field);
                plan.Origins[field.Name] = new List<string>(input.Origins[field.Name]);
                plan.Producers[field.Name] = input.Producers[field.Name];
            }

            List<string> valueOrigins = CollectOrigins(input.Origins, valueFields);
            plan.OutputFields.Add(new FieldSchema(step.TargetField!, FieldType.String, true, null));
            plan.OutputFields.Add(new FieldSchema(step.ValueField!, firstValueField.Type, false, firstValueField.Scale));
            plan.Origins[step.TargetField!] = new List<string>(valueOrigins);
            plan.Origins[step.ValueField!] = new List<string>(valueOrigins);
            plan.Producers[step.TargetField!] = step.Name;
            plan.Producers[step.ValueField!] = step.Name;
            return plan;
        }

        private static void AppendUnpivotRow(JsonObject row, List<string> keyFields, List<string> valueFields, TransformationStep step, RowStore output)
        {
            for (int index = 0; index < valueFields.Count; index++)
            {
                string valueField = valueFields[index];
                JsonObject outputRow = new JsonObject();
                for (int keyIndex = 0; keyIndex < keyFields.Count; keyIndex++)
                {
                    string keyField = keyFields[keyIndex];
                    JsonNode? keyNode;
                    if (row.TryGetPropertyValue(keyField, out keyNode))
                    {
                        outputRow[keyField] = keyNode == null ? null : keyNode.DeepClone();
                    }
                }

                outputRow[step.TargetField!] = JsonValue.Create(valueField);
                JsonNode? valueNode;
                if (row.TryGetPropertyValue(valueField, out valueNode))
                {
                    outputRow[step.ValueField!] = valueNode == null ? null : valueNode.DeepClone();
                }

                output.Add(outputRow);
            }
        }

        private static TransformationStepOutcome ExecuteSort(
            TransformationStep step,
            int stepIndex,
            TableState input,
            TransformationOptions options,
            SpillDirectory spill,
            CancellationToken cancellationToken)
        {
            TransformationSortComparer comparer = new TransformationSortComparer(input.Schema, step.SortKeys!, step.Name);
            RowStore output = new RowStore(spill, options.MaxInMemoryRows);
            IEnumerable<RowSequence> entries = ReadSequenced(input.Rows, cancellationToken);
            ExternalRowSorter.SortInto(entries, comparer, spill, options.MaxInMemoryRows, output, cancellationToken);
            Dictionary<string, List<string>> origins = CloneOrigins(input.Origins);
            Dictionary<string, string> producers = CloneProducers(input.Producers);
            TransformationStepCount count = new TransformationStepCount(stepIndex, step.Name, step.Kind, input.Rows.Count, output.Count, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            return new TransformationStepOutcome(new TableState(input.Schema, output, origins, producers), count, new List<LookupIssue>());
        }

        private static IEnumerable<RowSequence> ReadSequenced(RowStore store, CancellationToken cancellationToken)
        {
            long sequence = 0;
            foreach (JsonObject row in store.ReadRows(cancellationToken))
            {
                yield return new RowSequence(sequence, row);
                sequence++;
            }
        }

    }
}
