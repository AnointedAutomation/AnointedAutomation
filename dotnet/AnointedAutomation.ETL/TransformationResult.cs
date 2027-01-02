// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{

    /// <summary>Complete deterministic outcome of one transformation run.</summary>
    public sealed class TransformationResult
    {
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
}
