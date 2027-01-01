// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{
    /// <summary>Thrown when a transformation recipe is invalid, a step fails, or input does not fit the declared schema or types.</summary>
    public sealed class TransformationException : InvalidOperationException
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">A message with ids to act on; it must not contain raw business values.</param>
        public TransformationException(string message)
            : base(message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("The message must not be empty.", nameof(message));
            }
        }

        /// <summary>Creates the exception with an inner cause.</summary>
        /// <param name="message">A message with ids to act on; it must not contain raw business values.</param>
        /// <param name="innerException">The inner cause.</param>
        public TransformationException(string message, Exception innerException)
            : base(message, innerException)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("The message must not be empty.", nameof(message));
            }

            if (innerException == null)
            {
                throw new ArgumentNullException(nameof(innerException));
            }
        }
    }

    /// <summary>Thrown when a join or aggregate would exceed the configured expansion limits, so the run stops bounded.</summary>
    public sealed class TransformationLimitExceededException : InvalidOperationException
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">A message naming the step and the limit.</param>
        public TransformationLimitExceededException(string message)
            : base(message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("The message must not be empty.", nameof(message));
            }
        }
    }

    /// <summary>A named input table the recipe can join or union with.</summary>
    public sealed class TransformationTable
    {
        /// <summary>Creates an input table.</summary>
        /// <param name="schema">Declared schema name and fields.</param>
        /// <param name="rows">Input rows; missing fields stay absent and explicit nulls stay null.</param>
        public TransformationTable(DataSchema schema, IReadOnlyList<JsonObject> rows)
        {
            if (schema == null)
            {
                throw new ArgumentNullException(nameof(schema));
            }

            if (rows == null)
            {
                throw new ArgumentNullException(nameof(rows));
            }

            List<JsonObject> copy = new List<JsonObject>(rows.Count);
            for (int index = 0; index < rows.Count; index++)
            {
                if (rows[index] == null)
                {
                    throw new ArgumentException("The table rows contain a null entry at index " + index + ".", nameof(rows));
                }

                copy.Add((JsonObject)rows[index].DeepClone());
            }

            Schema = schema;
            Rows = new ReadOnlyCollection<JsonObject>(copy);
        }

        /// <summary>Gets the declared schema.</summary>
        public DataSchema Schema { get; }

        /// <summary>Gets the rows.</summary>
        public IReadOnlyList<JsonObject> Rows { get; }
    }

    /// <summary>Memory and expansion limits for one transformation run.</summary>
    public sealed class TransformationOptions
    {
        /// <summary>Gets or sets how many rows a working store keeps in memory before it spills to protected local storage.</summary>
        public int MaxInMemoryRows { get; set; } = 10000;

        /// <summary>Gets or sets the maximum number of output rows a lookup expansion may produce.</summary>
        public int MaxExpansionRows { get; set; } = 1000000;

        /// <summary>Gets or sets the maximum number of right rows one left lookup key may match.</summary>
        public int MaxExpansionPerKey { get; set; } = 1000;

        /// <summary>Gets or sets the parent directory of the protected spill directory; null uses the system temp directory.</summary>
        public string? SpillDirectory { get; set; }

        /// <summary>Validates the options and throws a clear error when a limit is out of range.</summary>
        public void Validate()
        {
            if (MaxInMemoryRows < 1)
            {
                throw new TransformationException("MaxInMemoryRows must be at least 1.");
            }

            if (MaxExpansionRows < 1)
            {
                throw new TransformationException("MaxExpansionRows must be at least 1.");
            }

            if (MaxExpansionPerKey < 1)
            {
                throw new TransformationException("MaxExpansionPerKey must be at least 1.");
            }
        }
    }

    /// <summary>Counts for one executed step.</summary>
    public sealed class TransformationStepCount
    {
        /// <summary>Creates step counts with the remaining counters zero.</summary>
        /// <param name="stepIndex">Zero-based step index.</param>
        /// <param name="stepName">Step name.</param>
        /// <param name="kind">Step kind.</param>
        /// <param name="inputRows">Rows read by the step.</param>
        /// <param name="outputRows">Rows written by the step.</param>
        /// <param name="filteredRows">Rows removed by a Filter step.</param>
        /// <param name="indeterminateRows">Rows whose Filter condition was indeterminate.</param>
        public TransformationStepCount(
            int stepIndex,
            string stepName,
            TransformationStepKind kind,
            int inputRows,
            int outputRows,
            int filteredRows,
            int indeterminateRows)
            : this(stepIndex, stepName, kind, inputRows, outputRows, filteredRows, indeterminateRows, 0, 0, 0, 0, 0, 0, 0)
        {
        }

        /// <summary>Creates step counts.</summary>
        /// <param name="stepIndex">Zero-based step index.</param>
        /// <param name="stepName">Step name.</param>
        /// <param name="kind">Step kind.</param>
        /// <param name="inputRows">Rows read by the step.</param>
        /// <param name="outputRows">Rows written by the step.</param>
        /// <param name="filteredRows">Rows removed by a Filter step.</param>
        /// <param name="indeterminateRows">Rows whose Filter condition was indeterminate.</param>
        /// <param name="distinctRemovedRows">Rows removed by a Distinct step.</param>
        /// <param name="unmatchedLeftRows">Left rows without a match in a Lookup step.</param>
        /// <param name="unmatchedRightRows">Right rows without a match in a Lookup step (Full join).</param>
        /// <param name="ambiguousLookups">Left rows that hit an ambiguous lookup key.</param>
        /// <param name="expandedRows">Extra output rows produced by a one-to-many expansion beyond one row per matched left row.</param>
        /// <param name="rightOnlyRows">Right-only rows emitted by a Full join.</param>
        /// <param name="defaultAppliedRows">Rows changed by a Default, Cast, Normalize, Split or Concatenate step.</param>
        public TransformationStepCount(
            int stepIndex,
            string stepName,
            TransformationStepKind kind,
            int inputRows,
            int outputRows,
            int filteredRows,
            int indeterminateRows,
            int distinctRemovedRows,
            int unmatchedLeftRows,
            int unmatchedRightRows,
            int ambiguousLookups,
            int expandedRows,
            int rightOnlyRows,
            int defaultAppliedRows)
        {
            if (stepIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(stepIndex), "The step index must not be negative.");
            }

            if (string.IsNullOrWhiteSpace(stepName))
            {
                throw new ArgumentException("The step name must not be empty.", nameof(stepName));
            }

            int[] counts = new int[] { inputRows, outputRows, filteredRows, indeterminateRows, distinctRemovedRows, unmatchedLeftRows, unmatchedRightRows, ambiguousLookups, expandedRows, rightOnlyRows, defaultAppliedRows };
            for (int index = 0; index < counts.Length; index++)
            {
                if (counts[index] < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(inputRows), "Step counts must not be negative.");
                }
            }

            AmbiguousLookups = ambiguousLookups;
            DefaultAppliedRows = defaultAppliedRows;
            DistinctRemovedRows = distinctRemovedRows;
            ExpandedRows = expandedRows;
            FilteredRows = filteredRows;
            IndeterminateRows = indeterminateRows;
            InputRows = inputRows;
            Kind = kind;
            OutputRows = outputRows;
            RightOnlyRows = rightOnlyRows;
            StepIndex = stepIndex;
            StepName = stepName;
            UnmatchedLeftRows = unmatchedLeftRows;
            UnmatchedRightRows = unmatchedRightRows;
        }

        /// <summary>Gets the ambiguous lookup left row count.</summary>
        public int AmbiguousLookups { get; }

        /// <summary>Gets rows changed by a per-row value step.</summary>
        public int DefaultAppliedRows { get; }

        /// <summary>Gets rows removed by Distinct.</summary>
        public int DistinctRemovedRows { get; }

        /// <summary>Gets extra rows produced by an expansion beyond one per matched left row.</summary>
        public int ExpandedRows { get; }

        /// <summary>Gets rows removed by Filter.</summary>
        public int FilteredRows { get; }

        /// <summary>Gets rows whose Filter condition was indeterminate.</summary>
        public int IndeterminateRows { get; }

        /// <summary>Gets rows read by the step.</summary>
        public int InputRows { get; }

        /// <summary>Gets the step kind.</summary>
        public TransformationStepKind Kind { get; }

        /// <summary>Gets rows written by the step.</summary>
        public int OutputRows { get; }

        /// <summary>Gets right-only rows emitted by a Full join.</summary>
        public int RightOnlyRows { get; }

        /// <summary>Gets the zero-based step index.</summary>
        public int StepIndex { get; }

        /// <summary>Gets the step name.</summary>
        public string StepName { get; }

        /// <summary>Gets left rows without a match.</summary>
        public int UnmatchedLeftRows { get; }

        /// <summary>Gets right rows without a match.</summary>
        public int UnmatchedRightRows { get; }
    }

    /// <summary>One lookup issue with a key hash only, never the raw business key.</summary>
    public sealed class LookupIssue
    {
        /// <summary>Creates a lookup issue.</summary>
        /// <param name="stepName">Step name.</param>
        /// <param name="keyHash">SHA-256 hex hash of the composite lookup key.</param>
        /// <param name="reasonCode">Machine code: missing-key, ambiguous-key or ambiguous-right-key.</param>
        /// <param name="affectedLeftRows">Left rows affected.</param>
        /// <param name="affectedRightRows">Right rows affected.</param>
        public LookupIssue(string stepName, string keyHash, string reasonCode, int affectedLeftRows, int affectedRightRows)
        {
            if (string.IsNullOrWhiteSpace(stepName))
            {
                throw new ArgumentException("The step name must not be empty.", nameof(stepName));
            }

            if (string.IsNullOrWhiteSpace(keyHash))
            {
                throw new ArgumentException("The key hash must not be empty.", nameof(keyHash));
            }

            if (string.IsNullOrWhiteSpace(reasonCode))
            {
                throw new ArgumentException("The reason code must not be empty.", nameof(reasonCode));
            }

            AffectedLeftRows = affectedLeftRows;
            AffectedRightRows = affectedRightRows;
            KeyHash = keyHash;
            ReasonCode = reasonCode;
            StepName = stepName;
        }

        /// <summary>Gets affected left rows.</summary>
        public int AffectedLeftRows { get; }

        /// <summary>Gets affected right rows.</summary>
        public int AffectedRightRows { get; }

        /// <summary>Gets the key hash.</summary>
        public string KeyHash { get; }

        /// <summary>Gets the reason code.</summary>
        public string ReasonCode { get; }

        /// <summary>Gets the step name.</summary>
        public string StepName { get; }
    }

    /// <summary>Origin of one output field.</summary>
    public sealed class FieldLineageEntry
    {
        /// <summary>Creates a lineage entry.</summary>
        /// <param name="field">Output field name.</param>
        /// <param name="sourceFields">Source field names, in order of appearance.</param>
        /// <param name="producedByStep">Step name that produced the field.</param>
        public FieldLineageEntry(string field, IReadOnlyList<string> sourceFields, string producedByStep)
        {
            if (string.IsNullOrWhiteSpace(field))
            {
                throw new ArgumentException("The field name must not be empty.", nameof(field));
            }

            if (sourceFields == null)
            {
                throw new ArgumentNullException(nameof(sourceFields));
            }

            if (string.IsNullOrWhiteSpace(producedByStep))
            {
                throw new ArgumentException("The producing step name must not be empty.", nameof(producedByStep));
            }

            List<string> copy = new List<string>(sourceFields.Count);
            for (int index = 0; index < sourceFields.Count; index++)
            {
                if (string.IsNullOrWhiteSpace(sourceFields[index]))
                {
                    throw new ArgumentException("A source field name must not be empty.", nameof(sourceFields));
                }

                copy.Add(sourceFields[index]);
            }

            Field = field;
            ProducedByStep = producedByStep;
            SourceFields = new ReadOnlyCollection<string>(copy);
        }

        /// <summary>Gets the output field name.</summary>
        public string Field { get; }

        /// <summary>Gets the step that produced the field.</summary>
        public string ProducedByStep { get; }

        /// <summary>Gets the source field names.</summary>
        public IReadOnlyList<string> SourceFields { get; }
    }

    /// <summary>Complete deterministic outcome of one transformation run.</summary>
    public sealed class TransformationResult
    {
        /// <summary>Creates a transformation result without lineage, lookup issues or spill details.</summary>
        /// <param name="recipeName">Recipe name.</param>
        /// <param name="planVersion">Recipe plan version.</param>
        /// <param name="recipeHash">Recipe hash.</param>
        /// <param name="schema">Output schema.</param>
        /// <param name="rows">Output rows.</param>
        /// <param name="inputRows">Input row count before any step.</param>
        /// <param name="stepCounts">Counts for every step in order.</param>
        public TransformationResult(
            string recipeName,
            string planVersion,
            string recipeHash,
            DataSchema schema,
            IReadOnlyList<JsonObject> rows,
            int inputRows,
            IReadOnlyList<TransformationStepCount> stepCounts)
            : this(recipeName, planVersion, recipeHash, schema, rows, inputRows, stepCounts, Array.Empty<FieldLineageEntry>(), Array.Empty<LookupIssue>(), 0, false)
        {
        }

        /// <summary>Creates a transformation result.</summary>
        /// <param name="recipeName">Recipe name.</param>
        /// <param name="planVersion">Recipe plan version.</param>
        /// <param name="recipeHash">Recipe hash.</param>
        /// <param name="schema">Output schema.</param>
        /// <param name="rows">Output rows.</param>
        /// <param name="inputRows">Input row count before any step.</param>
        /// <param name="stepCounts">Counts for every step in order.</param>
        /// <param name="lineage">Final field lineage.</param>
        /// <param name="lookupIssues">Lookup issues with key hashes only.</param>
        /// <param name="spillFilesCreated">Number of spill files created during the run.</param>
        /// <param name="spilled">Whether any working store spilled to local storage.</param>
        public TransformationResult(
            string recipeName,
            string planVersion,
            string recipeHash,
            DataSchema schema,
            IReadOnlyList<JsonObject> rows,
            int inputRows,
            IReadOnlyList<TransformationStepCount> stepCounts,
            IReadOnlyList<FieldLineageEntry> lineage,
            IReadOnlyList<LookupIssue> lookupIssues,
            int spillFilesCreated,
            bool spilled)
        {
            if (string.IsNullOrWhiteSpace(recipeName))
            {
                throw new ArgumentException("The recipe name must not be empty.", nameof(recipeName));
            }

            if (string.IsNullOrWhiteSpace(planVersion))
            {
                throw new ArgumentException("The plan version must not be empty.", nameof(planVersion));
            }

            if (string.IsNullOrWhiteSpace(recipeHash))
            {
                throw new ArgumentException("The recipe hash must not be empty.", nameof(recipeHash));
            }

            if (schema == null)
            {
                throw new ArgumentNullException(nameof(schema));
            }

            if (rows == null)
            {
                throw new ArgumentNullException(nameof(rows));
            }

            if (stepCounts == null)
            {
                throw new ArgumentNullException(nameof(stepCounts));
            }

            if (lineage == null)
            {
                throw new ArgumentNullException(nameof(lineage));
            }

            if (lookupIssues == null)
            {
                throw new ArgumentNullException(nameof(lookupIssues));
            }

            InputRows = inputRows;
            Lineage = new ReadOnlyCollection<FieldLineageEntry>(new List<FieldLineageEntry>(lineage));
            LookupIssues = new ReadOnlyCollection<LookupIssue>(new List<LookupIssue>(lookupIssues));
            OutputRows = rows.Count;
            PlanVersion = planVersion;
            RecipeHash = recipeHash;
            RecipeName = recipeName;
            Rows = new ReadOnlyCollection<JsonObject>(new List<JsonObject>(rows));
            Schema = schema;
            Spilled = spilled;
            SpillFilesCreated = spillFilesCreated;
            StepCounts = new ReadOnlyCollection<TransformationStepCount>(new List<TransformationStepCount>(stepCounts));
        }

        /// <summary>Gets the input row count.</summary>
        public int InputRows { get; }

        /// <summary>Gets the final field lineage.</summary>
        public IReadOnlyList<FieldLineageEntry> Lineage { get; }

        /// <summary>Gets lookup issues with key hashes only.</summary>
        public IReadOnlyList<LookupIssue> LookupIssues { get; }

        /// <summary>Gets the output row count.</summary>
        public int OutputRows { get; }

        /// <summary>Gets the recipe plan version.</summary>
        public string PlanVersion { get; }

        /// <summary>Gets the recipe hash.</summary>
        public string RecipeHash { get; }

        /// <summary>Gets the recipe name.</summary>
        public string RecipeName { get; }

        /// <summary>Gets the output rows.</summary>
        public IReadOnlyList<JsonObject> Rows { get; }

        /// <summary>Gets the output schema.</summary>
        public DataSchema Schema { get; }

        /// <summary>Gets whether any working store spilled.</summary>
        public bool Spilled { get; }

        /// <summary>Gets the number of spill files created.</summary>
        public int SpillFilesCreated { get; }

        /// <summary>Gets the per-step counts.</summary>
        public IReadOnlyList<TransformationStepCount> StepCounts { get; }
    }

    /// <summary>A bounded preview of the result: the first declared rows plus full counts and lineage.</summary>
    public sealed class TransformationPreview
    {
        /// <summary>Creates a preview.</summary>
        /// <param name="result">Full result.</param>
        /// <param name="rows">First rows of the result.</param>
        public TransformationPreview(TransformationResult result, IReadOnlyList<JsonObject> rows)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            if (rows == null)
            {
                throw new ArgumentNullException(nameof(rows));
            }

            List<JsonObject> copy = new List<JsonObject>(rows.Count);
            for (int index = 0; index < rows.Count; index++)
            {
                if (rows[index] == null)
                {
                    throw new ArgumentException("The preview rows contain a null entry at index " + index + ".", nameof(rows));
                }

                copy.Add((JsonObject)rows[index].DeepClone());
            }

            PreviewRows = new ReadOnlyCollection<JsonObject>(copy);
            Result = result;
        }

        /// <summary>Gets the preview rows.</summary>
        public IReadOnlyList<JsonObject> PreviewRows { get; }

        /// <summary>Gets the full result with counts and lineage.</summary>
        public TransformationResult Result { get; }
    }
}
