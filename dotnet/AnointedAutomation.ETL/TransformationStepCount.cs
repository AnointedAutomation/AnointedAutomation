// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{

    /// <summary>Counts for one executed step.</summary>
    public sealed class TransformationStepCount
    {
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
}
