// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace AnointedAutomation.ETL
{
    /// <summary>Action taken when a quality gate fails.</summary>
    public enum QualityGateAction
    {
        /// <summary>The action was not specified.</summary>
        Unknown = 0,
        /// <summary>Record a warning but allow the run to continue.</summary>
        Warn = 1,
        /// <summary>Quarantine affected rows; the run may continue for non-affected rows.</summary>
        Quarantine = 2,
        /// <summary>Block the run before any target write.</summary>
        Block = 3
    }

    /// <summary>When a quality gate is evaluated.</summary>
    public enum QualityGatePhase
    {
        /// <summary>The phase was not specified.</summary>
        Unknown = 0,
        /// <summary>Evaluate before loading/mapping rows to target.</summary>
        PreLoad = 1,
        /// <summary>Evaluate after target writes over the written and skipped rows.</summary>
        PostLoad = 2
    }

    /// <summary>Supported built-in quality gate checks.</summary>
    public enum QualityCheckKind
    {
        /// <summary>The check kind was not specified.</summary>
        Unknown = 0,
        /// <summary>Field must be present and non-empty/non-null.</summary>
        NotNull = 1,
        /// <summary>Composite key must be unique.</summary>
        Unique = 2,
        /// <summary>Value must be in an accepted set.</summary>
        AcceptedValues = 3,
        /// <summary>Two numeric/string fields must satisfy a comparison.</summary>
        CrossField = 4,
        /// <summary>Referenced key must exist in a declared reference set.</summary>
        ForeignKeyExists = 5,
        /// <summary>Count of rows per key must be within bounds.</summary>
        Cardinality = 6,
        /// <summary>A datetime field must be within allowed age.</summary>
        Freshness = 7,
        /// <summary>Non-null ratio for a field must meet threshold.</summary>
        Completeness = 8,
        /// <summary>An aggregate over a numeric field must match an expected invariant.</summary>
        AggregateInvariant = 9,
        /// <summary>Observed source schema fingerprint must match expected baseline.</summary>
        SchemaFingerprint = 10,
        /// <summary>Observed row count must be within expected bounds.</summary>
        RowCount = 11,
        /// <summary>Observed null ratio for a field must be within expected bound.</summary>
        NullRatio = 12,
        /// <summary>Observed distinct count for a field must be within expected bounds.</summary>
        DistinctCount = 13
    }

    /// <summary>Comparison operator for cross-field/aggregate checks.</summary>
    public enum QualityComparison
    {
        /// <summary>Not specified.</summary>
        Unknown = 0,
        /// <summary>Equal.</summary>
        Equal = 1,
        /// <summary>Not equal.</summary>
        NotEqual = 2,
        /// <summary>Less than.</summary>
        LessThan = 3,
        /// <summary>Less than or equal.</summary>
        LessThanOrEqual = 4,
        /// <summary>Greater than.</summary>
        GreaterThan = 5,
        /// <summary>Greater than or equal.</summary>
        GreaterThanOrEqual = 6
    }

    /// <summary>Declarative quality gate rule. Values are metadata only; no raw business records.</summary>
    public sealed class QualityGateRule
    {
        /// <summary>Creates a rule.</summary>
        public QualityGateRule(QualityGateRuleSpec spec)
        {
            if (spec == null) { throw new ArgumentNullException(nameof(spec)); }
            if (string.IsNullOrWhiteSpace(spec.Name)) { throw new ArgumentException("The quality gate name must not be empty.", nameof(spec)); }
            if (spec.Phase == QualityGatePhase.Unknown) { throw new ArgumentException("The quality gate phase must be specified for '" + spec.Name + "'.", nameof(spec)); }
            if (spec.Action == QualityGateAction.Unknown) { throw new ArgumentException("The quality gate action must be specified for '" + spec.Name + "'.", nameof(spec)); }
            if (spec.Kind == QualityCheckKind.Unknown) { throw new ArgumentException("The quality gate kind must be specified for '" + spec.Name + "'.", nameof(spec)); }
            if (spec.MaxViolations < 0) { throw new ArgumentOutOfRangeException(nameof(spec), "MaxViolations must not be negative for '" + spec.Name + "'."); }
            if (spec.MaxExamples < 0 || spec.MaxExamples > 100) { throw new ArgumentOutOfRangeException(nameof(spec), "MaxExamples must be from 0 to 100 for '" + spec.Name + "'."); }
            Name = spec.Name;
            Phase = spec.Phase;
            Action = spec.Action;
            Kind = spec.Kind;
            Field = spec.Field;
            OtherField = spec.OtherField;
            Fields = CopyStrings(spec.Fields);
            AcceptedValues = CopyStrings(spec.AcceptedValues);
            ReferenceKeys = CopyStrings(spec.ReferenceKeys);
            Comparison = spec.Comparison;
            ExpectedString = spec.ExpectedString;
            MinDecimal = spec.MinDecimal;
            MaxDecimal = spec.MaxDecimal;
            MinInt = spec.MinInt;
            MaxInt = spec.MaxInt;
            MaxViolations = spec.MaxViolations;
            MaxExamples = spec.MaxExamples;
            BaselineVersion = spec.BaselineVersion;
        }

        /// <summary>Gets action.</summary>
        [JsonPropertyOrder(3)] public QualityGateAction Action { get; }
        /// <summary>Gets accepted values for AcceptedValues checks.</summary>
        [JsonPropertyOrder(9)] public IReadOnlyList<string> AcceptedValues { get; }
        /// <summary>Gets baseline version label for drift checks.</summary>
        [JsonPropertyOrder(18)] public string? BaselineVersion { get; }
        /// <summary>Gets comparison operator.</summary>
        [JsonPropertyOrder(11)] public QualityComparison Comparison { get; }
        /// <summary>Gets expected string (for schema fingerprint/checksum invariants).</summary>
        [JsonPropertyOrder(12)] public string? ExpectedString { get; }
        /// <summary>Gets field name.</summary>
        [JsonPropertyOrder(5)] public string? Field { get; }
        /// <summary>Gets field list (uniqueness/cross-field groups).</summary>
        [JsonPropertyOrder(7)] public IReadOnlyList<string> Fields { get; }
        /// <summary>Gets check kind.</summary>
        [JsonPropertyOrder(4)] public QualityCheckKind Kind { get; }
        /// <summary>Gets maximum decimal bound.</summary>
        [JsonPropertyOrder(14)] public decimal? MaxDecimal { get; }
        /// <summary>Gets maximum examples kept.</summary>
        [JsonPropertyOrder(17)] public int MaxExamples { get; }
        /// <summary>Gets maximum integer bound.</summary>
        [JsonPropertyOrder(16)] public int? MaxInt { get; }
        /// <summary>Gets allowed violation count before action triggers.</summary>
        [JsonPropertyOrder(10)] public int MaxViolations { get; }
        /// <summary>Gets minimum decimal bound.</summary>
        [JsonPropertyOrder(13)] public decimal? MinDecimal { get; }
        /// <summary>Gets minimum integer bound.</summary>
        [JsonPropertyOrder(15)] public int? MinInt { get; }
        /// <summary>Gets rule name.</summary>
        [JsonPropertyOrder(0)] public string Name { get; }
        /// <summary>Gets second field name.</summary>
        [JsonPropertyOrder(6)] public string? OtherField { get; }
        /// <summary>Gets phase.</summary>
        [JsonPropertyOrder(2)] public QualityGatePhase Phase { get; }
        /// <summary>Gets reference keys for foreign-key existence checks.</summary>
        [JsonPropertyOrder(8)] public IReadOnlyList<string> ReferenceKeys { get; }

        private static IReadOnlyList<string> CopyStrings(IReadOnlyList<string>? values)
        {
            if (values == null) { return Array.Empty<string>(); }
            List<string> copy = new List<string>(values.Count);
            for (int i = 0; i < values.Count; i++)
            {
                string value = values[i];
                if (value == null) { throw new ArgumentException("The list contains a null value."); }
                copy.Add(value);
            }

            return new ReadOnlyCollection<string>(copy);
        }
    }

    /// <summary>Input for <see cref="QualityGateRule"/>.</summary>
    public sealed class QualityGateRuleSpec
    {
        /// <summary>Gets or sets action.</summary>
        public QualityGateAction Action { get; set; }
        /// <summary>Gets or sets accepted values.</summary>
        public IReadOnlyList<string>? AcceptedValues { get; set; }
        /// <summary>Gets or sets baseline version.</summary>
        public string? BaselineVersion { get; set; }
        /// <summary>Gets or sets comparison.</summary>
        public QualityComparison Comparison { get; set; }
        /// <summary>Gets or sets expected string.</summary>
        public string? ExpectedString { get; set; }
        /// <summary>Gets or sets field.</summary>
        public string? Field { get; set; }
        /// <summary>Gets or sets fields.</summary>
        public IReadOnlyList<string>? Fields { get; set; }
        /// <summary>Gets or sets kind.</summary>
        public QualityCheckKind Kind { get; set; }
        /// <summary>Gets or sets max decimal.</summary>
        public decimal? MaxDecimal { get; set; }
        /// <summary>Gets or sets max examples.</summary>
        public int MaxExamples { get; set; }
        /// <summary>Gets or sets max int.</summary>
        public int? MaxInt { get; set; }
        /// <summary>Gets or sets max violations.</summary>
        public int MaxViolations { get; set; }
        /// <summary>Gets or sets min decimal.</summary>
        public decimal? MinDecimal { get; set; }
        /// <summary>Gets or sets min int.</summary>
        public int? MinInt { get; set; }
        /// <summary>Gets or sets name.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>Gets or sets other field.</summary>
        public string? OtherField { get; set; }
        /// <summary>Gets or sets phase.</summary>
        public QualityGatePhase Phase { get; set; }
        /// <summary>Gets or sets reference keys.</summary>
        public IReadOnlyList<string>? ReferenceKeys { get; set; }
    }

    /// <summary>One bounded quality gate finding. Contains no raw business values.</summary>
    public sealed class QualityGateFinding
    {
        /// <summary>Creates a finding.</summary>
        public QualityGateFinding(string gateName, QualityGateAction action, string reasonCode, string message, int violationCount, int denominator, JsonObject? evidence)
        {
            if (string.IsNullOrWhiteSpace(gateName)) { throw new ArgumentException("The gate name must not be empty.", nameof(gateName)); }
            if (action == QualityGateAction.Unknown) { throw new ArgumentException("The gate action must be specified.", nameof(action)); }
            if (string.IsNullOrWhiteSpace(reasonCode)) { throw new ArgumentException("The reason code must not be empty.", nameof(reasonCode)); }
            if (string.IsNullOrWhiteSpace(message)) { throw new ArgumentException("The message must not be empty.", nameof(message)); }
            if (violationCount < 0) { throw new ArgumentOutOfRangeException(nameof(violationCount), "Violation count must not be negative."); }
            if (denominator < 0) { throw new ArgumentOutOfRangeException(nameof(denominator), "Denominator must not be negative."); }
            if (violationCount > denominator) { throw new ArgumentOutOfRangeException(nameof(violationCount), "Violation count must not exceed denominator."); }
            Action = action;
            Denominator = denominator;
            Evidence = evidence;
            GateName = gateName;
            Message = message;
            ReasonCode = reasonCode;
            ViolationCount = violationCount;
        }

        /// <summary>Gets action.</summary>
        [JsonPropertyOrder(1)] public QualityGateAction Action { get; }
        /// <summary>Gets denominator.</summary>
        [JsonPropertyOrder(5)] public int Denominator { get; }
        /// <summary>Gets bounded evidence.</summary>
        [JsonPropertyOrder(6)] public JsonObject? Evidence { get; }
        /// <summary>Gets gate name.</summary>
        [JsonPropertyOrder(0)] public string GateName { get; }
        /// <summary>Gets safe message.</summary>
        [JsonPropertyOrder(3)] public string Message { get; }
        /// <summary>Gets reason code.</summary>
        [JsonPropertyOrder(2)] public string ReasonCode { get; }
        /// <summary>Gets violation count.</summary>
        [JsonPropertyOrder(4)] public int ViolationCount { get; }
    }

    /// <summary>Result of evaluating quality gates for a run phase.</summary>
    public sealed class QualityGateReport
    {
        /// <summary>Creates a report.</summary>
        public QualityGateReport(QualityGatePhase phase, IReadOnlyList<QualityGateFinding> findings)
        {
            if (phase == QualityGatePhase.Unknown) { throw new ArgumentException("The phase must be specified.", nameof(phase)); }
            if (findings == null) { throw new ArgumentNullException(nameof(findings)); }
            List<QualityGateFinding> copy = new List<QualityGateFinding>(findings.Count);
            bool blocked = false;
            bool hasWarnings = false;
            for (int i = 0; i < findings.Count; i++)
            {
                QualityGateFinding finding = findings[i];
                if (finding == null) { throw new ArgumentException("The findings contain a null entry.", nameof(findings)); }
                copy.Add(finding);
                if (finding.Action == QualityGateAction.Block) { blocked = true; }
                if (finding.Action == QualityGateAction.Warn || finding.Action == QualityGateAction.Quarantine) { hasWarnings = true; }
            }

            Findings = new ReadOnlyCollection<QualityGateFinding>(copy);
            HasBlockingFailure = blocked;
            HasWarnings = hasWarnings;
            Phase = phase;
        }

        /// <summary>Gets findings.</summary>
        [JsonPropertyOrder(3)] public IReadOnlyList<QualityGateFinding> Findings { get; }
        /// <summary>Gets whether any blocking failure occurred.</summary>
        [JsonPropertyOrder(1)] public bool HasBlockingFailure { get; }
        /// <summary>Gets whether any warning/quarantine finding occurred.</summary>
        [JsonPropertyOrder(2)] public bool HasWarnings { get; }
        /// <summary>Gets phase.</summary>
        [JsonPropertyOrder(0)] public QualityGatePhase Phase { get; }
    }
}
