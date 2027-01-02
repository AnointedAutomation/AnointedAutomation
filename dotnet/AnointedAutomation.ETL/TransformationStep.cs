// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using AnointedAutomation.RulesEngine;

namespace AnointedAutomation.ETL
{

    /// <summary>One declarative transformation step. Only the properties of its kind are used.</summary>
    public sealed class TransformationStep
    {
        /// <summary>Gets or sets the step name used in counts and lineage.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the step kind.</summary>
        public TransformationStepKind Kind { get; set; }

        /// <summary>Gets or sets the fields for Select.</summary>
        public List<string>? SelectFields { get; set; }

        /// <summary>Gets or sets the renames for Rename.</summary>
        public List<FieldRename>? RenameFields { get; set; }

        /// <summary>Gets or sets the fields for Drop.</summary>
        public List<string>? DropFields { get; set; }

        /// <summary>Gets or sets the condition for Filter.</summary>
        public ConditionSpec? Condition { get; set; }

        /// <summary>Gets or sets how Filter treats an indeterminate condition.</summary>
        public FilterIndeterminatePolicy IndeterminatePolicy { get; set; }

        /// <summary>Gets or sets the field for Cast, Default, Normalize, Split or Lookup pivot steps as declared.</summary>
        public string? SourceField { get; set; }

        /// <summary>Gets or sets the target type for Cast.</summary>
        public FieldType TargetType { get; set; }

        /// <summary>Gets or sets the target decimal scale for Cast.</summary>
        public int? TargetScale { get; set; }

        /// <summary>Gets or sets the default value for Default.</summary>
        public JsonNode? DefaultValue { get; set; }

        /// <summary>Gets or sets whether Default fills a missing field.</summary>
        public bool ApplyToMissing { get; set; }

        /// <summary>Gets or sets whether Default fills an explicit null.</summary>
        public bool ApplyToNull { get; set; }

        /// <summary>Gets or sets the normalizers for Normalize, applied in order.</summary>
        public List<NormalizerKind>? Normalizers { get; set; }

        /// <summary>Gets or sets the delimiter for Split.</summary>
        public string? Delimiter { get; set; }

        /// <summary>Gets or sets the target fields for Split.</summary>
        public List<string>? TargetFields { get; set; }

        /// <summary>Gets or sets the source fields for Concatenate.</summary>
        public List<string>? SourceFields { get; set; }

        /// <summary>Gets or sets the separator for Concatenate.</summary>
        public string? Separator { get; set; }

        /// <summary>Gets or sets the target field for Concatenate or the name field for Unpivot.</summary>
        public string? TargetField { get; set; }

        /// <summary>Gets or sets how Concatenate treats a missing or null value.</summary>
        public ConcatenateNullHandling NullHandling { get; set; }

        /// <summary>Gets or sets the named table for Union or Lookup.</summary>
        public string? TableName { get; set; }

        /// <summary>Gets or sets the left key fields for Lookup.</summary>
        public List<string>? LeftKeyFields { get; set; }

        /// <summary>Gets or sets the right key fields for Lookup.</summary>
        public List<string>? RightKeyFields { get; set; }

        /// <summary>Gets or sets the join kind for Lookup.</summary>
        public LookupJoinKind JoinKind { get; set; }

        /// <summary>Gets or sets the declared cardinality for Lookup.</summary>
        public LookupCardinality Cardinality { get; set; }

        /// <summary>Gets or sets the prefix added to right lookup field names.</summary>
        public string? RightPrefix { get; set; }

        /// <summary>Gets or sets the right fields to include; null keeps every right field.</summary>
        public List<string>? RightFields { get; set; }

        /// <summary>Gets or sets the key fields for Distinct; null or empty uses every field.</summary>
        public List<string>? DistinctFields { get; set; }

        /// <summary>Gets or sets the group key fields for GroupAggregate; null or empty computes one global row.</summary>
        public List<string>? GroupByFields { get; set; }

        /// <summary>Gets or sets the aggregate outputs for GroupAggregate.</summary>
        public List<AggregateSpec>? Aggregates { get; set; }

        /// <summary>Gets or sets the key fields kept by Pivot or Unpivot.</summary>
        public List<string>? KeyFields { get; set; }

        /// <summary>Gets or sets the pivot field for Pivot.</summary>
        public string? PivotField { get; set; }

        /// <summary>Gets or sets the value field for Pivot or the output value field for Unpivot.</summary>
        public string? ValueField { get; set; }

        /// <summary>Gets or sets the pivot value columns for Pivot.</summary>
        public List<PivotColumnSpec>? PivotColumns { get; set; }

        /// <summary>Gets or sets the value fields for Unpivot.</summary>
        public List<string>? ValueFields { get; set; }

        /// <summary>Gets or sets the sort keys for Sort.</summary>
        public List<SortKeySpec>? SortKeys { get; set; }
    }
}
