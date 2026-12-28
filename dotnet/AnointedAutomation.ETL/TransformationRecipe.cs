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
    /// <summary>The transformation a recipe step performs.</summary>
    public enum TransformationStepKind
    {
        /// <summary>The step kind was not specified.</summary>
        Unknown = 0,
        /// <summary>Keep only the declared fields, in the declared order.</summary>
        Select = 1,
        /// <summary>Rename fields without changing their values.</summary>
        Rename = 2,
        /// <summary>Remove the declared fields.</summary>
        Drop = 3,
        /// <summary>Keep rows whose typed rule condition is true.</summary>
        Filter = 4,
        /// <summary>Explicitly cast one field to another declared type with an explicit decimal scale.</summary>
        Cast = 5,
        /// <summary>Fill a missing or null field with an explicit default value.</summary>
        Default = 6,
        /// <summary>Trim, collapse whitespace or change case of a text field.</summary>
        Normalize = 7,
        /// <summary>Split one text field into declared target fields.</summary>
        Split = 8,
        /// <summary>Join several fields into one target field.</summary>
        Concatenate = 9,
        /// <summary>Append rows from another named table.</summary>
        Union = 10,
        /// <summary>Join rows with another named table by key.</summary>
        Lookup = 11,
        /// <summary>Remove duplicate rows by the declared key fields, keeping the first.</summary>
        Distinct = 12,
        /// <summary>Group rows and compute aggregates with Reporting semantics (count, sum, min, max, average).</summary>
        GroupAggregate = 13,
        /// <summary>Turn row values of one field into declared columns.</summary>
        Pivot = 14,
        /// <summary>Turn declared columns into name/value row pairs.</summary>
        Unpivot = 15,
        /// <summary>Stable sort by declared key fields.</summary>
        Sort = 16
    }

    /// <summary>How a lookup join treats rows without a match on the other side.</summary>
    public enum LookupJoinKind
    {
        /// <summary>The join kind was not specified.</summary>
        Unknown = 0,
        /// <summary>Keep only matched rows.</summary>
        Inner = 1,
        /// <summary>Keep every left row and matched right fields; unmatched left rows are kept without right fields.</summary>
        Left = 2,
        /// <summary>Keep every left row and every unmatched right row.</summary>
        Full = 3
    }

    /// <summary>The declared relationship between the left and right lookup keys.</summary>
    public enum LookupCardinality
    {
        /// <summary>The cardinality was not specified.</summary>
        Unknown = 0,
        /// <summary>One left key matches at most one right row; duplicate right keys are reported as ambiguous.</summary>
        OneToOne = 1,
        /// <summary>One left key may match several right rows; the expansion budget bounds the result.</summary>
        OneToMany = 2,
        /// <summary>Several left rows and several right rows may share a key; the expansion budget bounds the result.</summary>
        ManyToMany = 3
    }

    /// <summary>What a filter does when a comparison cannot be decided because a field is missing, null or of another type.</summary>
    public enum FilterIndeterminatePolicy
    {
        /// <summary>The policy was not specified.</summary>
        Unknown = 0,
        /// <summary>Drop the row and count it as indeterminate.</summary>
        Exclude = 1,
        /// <summary>Keep the row and count it as indeterminate.</summary>
        Include = 2,
        /// <summary>Fail the run with a clear error.</summary>
        Error = 3
    }

    /// <summary>A text normalizer the recipe can declare; each maps to a normalizer in AnointedAutomation.DataQuality.</summary>
    public enum NormalizerKind
    {
        /// <summary>The normalizer was not specified.</summary>
        Unknown = 0,
        /// <summary>Trim leading and trailing whitespace.</summary>
        Trim = 1,
        /// <summary>Change letters to upper case with the invariant culture.</summary>
        Upper = 2,
        /// <summary>Change letters to lower case with the invariant culture.</summary>
        Lower = 3,
        /// <summary>Trim and collapse internal whitespace runs to one space.</summary>
        WhitespaceCollapse = 4
    }

    /// <summary>How concatenation treats a missing or null source value.</summary>
    public enum ConcatenateNullHandling
    {
        /// <summary>The handling was not specified.</summary>
        Unknown = 0,
        /// <summary>Fail the row with a clear error.</summary>
        Fail = 1,
        /// <summary>Treat a missing or null value as an empty string.</summary>
        TreatAsEmpty = 2
    }

    /// <summary>The kind of node in a declarative rule condition.</summary>
    public enum ConditionNodeKind
    {
        /// <summary>The node kind was not specified.</summary>
        Unknown = 0,
        /// <summary>Compare one typed field with a value.</summary>
        Comparison = 1,
        /// <summary>All children must be true.</summary>
        All = 2,
        /// <summary>At least one child must be true.</summary>
        Any = 3,
        /// <summary>Negate one child.</summary>
        Not = 4,
        /// <summary>Test that one field is present and null.</summary>
        NullCheck = 5
    }

    /// <summary>One field rename pair.</summary>
    public sealed class FieldRename
    {
        /// <summary>Gets or sets the current field name.</summary>
        public string From { get; set; } = string.Empty;

        /// <summary>Gets or sets the new field name.</summary>
        public string To { get; set; } = string.Empty;
    }

    /// <summary>The aggregate a GroupAggregate step computes over its group's rows, matching Reporting semantics.</summary>
    public enum TransformationAggregateKind
    {
        /// <summary>The aggregate kind was not specified.</summary>
        Unknown = 0,
        /// <summary>Counts rows, or non-null values of a field.</summary>
        Count = 1,
        /// <summary>Sums decimal values.</summary>
        Sum = 2,
        /// <summary>Finds the minimum decimal value.</summary>
        Min = 3,
        /// <summary>Finds the maximum decimal value.</summary>
        Max = 4,
        /// <summary>Averages decimal values: sum divided by non-null count.</summary>
        Average = 5
    }

    /// <summary>One aggregate output column of a group step, using Reporting aggregate semantics.</summary>
    public sealed class AggregateSpec
    {
        /// <summary>Gets or sets the output field name.</summary>
        public string OutputField { get; set; } = string.Empty;

        /// <summary>Gets or sets the aggregate kind.</summary>
        public TransformationAggregateKind Kind { get; set; } = TransformationAggregateKind.Count;

        /// <summary>Gets or sets the source field; null only for a row count (<see cref="TransformationAggregateKind.Count"/>).</summary>
        public string? SourceField { get; set; }
    }

    /// <summary>One stable sort key.</summary>
    public sealed class SortKeySpec
    {
        /// <summary>Gets or sets the field name.</summary>
        public string Field { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the key sorts ascending.</summary>
        public bool Ascending { get; set; } = true;
    }

    /// <summary>One pivot value mapped to an output field name.</summary>
    public sealed class PivotColumnSpec
    {
        /// <summary>Gets or sets the pivot field value to match, as invariant scalar text.</summary>
        public string Value { get; set; } = string.Empty;

        /// <summary>Gets or sets the output field name.</summary>
        public string TargetField { get; set; } = string.Empty;
    }

    /// <summary>A declarative rule condition that compiles to an AnointedAutomation.RulesEngine expression.</summary>
    public sealed class ConditionSpec
    {
        /// <summary>Gets or sets the node kind.</summary>
        public ConditionNodeKind Kind { get; set; }

        /// <summary>Gets or sets the fact field for a comparison or null check.</summary>
        public string? FactField { get; set; }

        /// <summary>Gets or sets the comparison operator.</summary>
        public ComparisonOperator? Operator { get; set; }

        /// <summary>Gets or sets the comparison value as a JSON scalar.</summary>
        public JsonNode? Value { get; set; }

        /// <summary>Gets or sets the child conditions of All, Any or Not.</summary>
        public List<ConditionSpec>? Children { get; set; }
    }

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

    /// <summary>A versioned, serializable transformation recipe. The plan version is the contract consumed by callers.</summary>
    public sealed class TransformationRecipe
    {
        private const string SourceFieldSuffix = " source field";

        /// <summary>The only recipe plan version this engine accepts.</summary>
        public const string SupportedRecipeVersion = "1.0";

        private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
        {
            WriteIndented = false,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        /// <summary>Gets or sets the recipe contract version; must be <see cref="SupportedRecipeVersion"/>.</summary>
        public string PlanVersion { get; set; } = string.Empty;

        /// <summary>Gets or sets the recipe name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the declared input table schema.</summary>
        public DataSchema? SourceSchema { get; set; }

        /// <summary>Gets or sets the ordered transformation steps.</summary>
        public List<TransformationStep>? Steps { get; set; }

        /// <summary>Validates the recipe structure and every step declaration without running it.</summary>
        /// <exception cref="TransformationException">The recipe is invalid; the message names the problem.</exception>
        public void Validate()
        {
            if (!string.Equals(PlanVersion, SupportedRecipeVersion, StringComparison.Ordinal))
            {
                throw new TransformationException("The recipe plan version '" + PlanVersion + "' is not supported; the supported version is '" + SupportedRecipeVersion + "'.");
            }

            if (string.IsNullOrWhiteSpace(Name))
            {
                throw new TransformationException("The recipe name must not be empty.");
            }

            if (SourceSchema == null)
            {
                throw new TransformationException("The recipe source schema must be specified.");
            }

            ValidateSchemaFieldNames(SourceSchema, "source schema");
            if (Steps == null)
            {
                throw new TransformationException("The recipe steps must be specified.");
            }

            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < Steps.Count; index++)
            {
                TransformationStep step = Steps[index];
                if (step == null)
                {
                    throw new TransformationException("Recipe step " + index + " is null.");
                }

                if (string.IsNullOrWhiteSpace(step.Name))
                {
                    throw new TransformationException("Recipe step " + index + " must have a name.");
                }

                if (!names.Add(step.Name))
                {
                    throw new TransformationException("Recipe step name '" + step.Name + "' is used more than once.");
                }

                ValidateStep(step);
            }
        }

        /// <summary>Returns a stable SHA-256 hex hash of the validated recipe JSON.</summary>
        public string ComputeHash()
        {
            Validate();
            string json = JsonSerializer.Serialize(this, SerializerOptions);
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
        }

        /// <summary>Serializes the recipe to JSON.</summary>
        public string ToJson()
        {
            Validate();
            return JsonSerializer.Serialize(this, SerializerOptions);
        }

        /// <summary>Reads a recipe from JSON and validates it.</summary>
        /// <param name="json">Recipe JSON.</param>
        /// <returns>The validated recipe.</returns>
        public static TransformationRecipe FromJson(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            TransformationRecipe? recipe = JsonSerializer.Deserialize<TransformationRecipe>(json, SerializerOptions);
            if (recipe == null)
            {
                throw new TransformationException("The recipe JSON did not contain a recipe.");
            }

            recipe.Validate();
            return recipe;
        }

        internal static void ValidateSchemaFieldNames(DataSchema schema, string owner)
        {
            for (int index = 0; index < schema.Fields.Count; index++)
            {
                string name = schema.Fields[index].Name;
                if (name.IndexOf('.', StringComparison.Ordinal) >= 0 || name.IndexOf('[', StringComparison.Ordinal) >= 0 || name.IndexOf(']', StringComparison.Ordinal) >= 0)
                {
                    throw new TransformationException("Field '" + name + "' in the " + owner + " must not contain '.', '[' or ']'; use simple field names.");
                }
            }
        }

        internal static void RequireName(string? value, string owner)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new TransformationException(owner + " must not be empty.");
            }
        }

        internal static void RequireList<T>(IReadOnlyList<T>? list, string owner) where T : class
        {
            if (list == null)
            {
                throw new TransformationException(owner + " must be specified.");
            }

            for (int index = 0; index < list.Count; index++)
            {
                if (list[index] == null)
                {
                    throw new TransformationException(owner + " contains a null entry at index " + index + ".");
                }
            }
        }

        internal static void RequireNames(IReadOnlyList<string>? list, string owner, bool allowEmpty)
        {
            if (list == null)
            {
                throw new TransformationException(owner + " must be specified.");
            }

            if (!allowEmpty && list.Count == 0)
            {
                throw new TransformationException(owner + " must contain at least one field.");
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < list.Count; index++)
            {
                string name = list[index];
                if (string.IsNullOrWhiteSpace(name))
                {
                    throw new TransformationException(owner + " contains an empty field name at index " + index + ".");
                }

                if (!seen.Add(name))
                {
                    throw new TransformationException(owner + " names field '" + name + "' more than once.");
                }
            }
        }

        private static readonly Dictionary<TransformationStepKind, Action<TransformationStep>> StepValidators = BuildStepValidators();

        private static Dictionary<TransformationStepKind, Action<TransformationStep>> BuildStepValidators()
        {
            Dictionary<TransformationStepKind, Action<TransformationStep>> validators = new Dictionary<TransformationStepKind, Action<TransformationStep>>();
            validators[TransformationStepKind.Select] = ValidateSelectStep;
            validators[TransformationStepKind.Rename] = ValidateRenameStep;
            validators[TransformationStepKind.Drop] = ValidateDropStep;
            validators[TransformationStepKind.Filter] = ValidateFilterStep;
            validators[TransformationStepKind.Cast] = ValidateCastStep;
            validators[TransformationStepKind.Default] = ValidateDefaultStep;
            validators[TransformationStepKind.Normalize] = ValidateNormalizeStep;
            validators[TransformationStepKind.Split] = ValidateSplitStep;
            validators[TransformationStepKind.Concatenate] = ValidateConcatenateStep;
            validators[TransformationStepKind.Union] = ValidateUnionStep;
            validators[TransformationStepKind.Lookup] = ValidateLookupStep;
            validators[TransformationStepKind.Distinct] = ValidateDistinctStep;
            validators[TransformationStepKind.GroupAggregate] = ValidateGroupStep;
            validators[TransformationStepKind.Pivot] = ValidatePivotStep;
            validators[TransformationStepKind.Unpivot] = ValidateUnpivotStep;
            validators[TransformationStepKind.Sort] = ValidateSortStep;
            return validators;
        }

        private static void ValidateStep(TransformationStep step)
        {
            Action<TransformationStep>? validator;
            if (!StepValidators.TryGetValue(step.Kind, out validator))
            {
                throw new TransformationException("Step '" + step.Name + "' has unknown kind " + step.Kind + ".");
            }

            validator(step);
        }

        private static void ValidateSelectStep(TransformationStep step)
        {
            RequireNames(step.SelectFields, Owner(step) + " select fields", false);
        }

        private static void ValidateRenameStep(TransformationStep step)
        {
            string owner = Owner(step);
            RequireList(step.RenameFields, owner + " rename fields");
            if (step.RenameFields!.Count == 0)
            {
                throw new TransformationException(owner + " must declare at least one rename.");
            }

            HashSet<string> froms = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> tos = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < step.RenameFields.Count; index++)
            {
                FieldRename rename = step.RenameFields[index];
                RequireName(rename.From, owner + " rename field");
                RequireName(rename.To, owner + " rename target");
                if (!froms.Add(rename.From) || !tos.Add(rename.To))
                {
                    throw new TransformationException(owner + " renames a field more than once or renames two fields to the same name.");
                }
            }
        }

        private static void ValidateDropStep(TransformationStep step)
        {
            RequireNames(step.DropFields, Owner(step) + " drop fields", false);
        }

        private static void ValidateFilterStep(TransformationStep step)
        {
            string owner = Owner(step);
            if (step.Condition == null)
            {
                throw new TransformationException(owner + " must declare a condition.");
            }

            if (step.IndeterminatePolicy == FilterIndeterminatePolicy.Unknown)
            {
                throw new TransformationException(owner + " must declare how an indeterminate condition is handled.");
            }

            ValidateCondition(step.Condition, owner);
        }

        private static void ValidateCastStep(TransformationStep step)
        {
            string owner = Owner(step);
            RequireName(step.SourceField, owner + SourceFieldSuffix);
            if (step.TargetType == FieldType.Unknown)
            {
                throw new TransformationException(owner + " must declare a target type.");
            }

            ValidateCastScale(step, owner);
        }

        private static void ValidateDefaultStep(TransformationStep step)
        {
            string owner = Owner(step);
            RequireName(step.SourceField, owner + SourceFieldSuffix);
            if (step.DefaultValue == null)
            {
                throw new TransformationException(owner + " must declare a default value.");
            }

            if (!step.ApplyToMissing && !step.ApplyToNull)
            {
                throw new TransformationException(owner + " must declare whether the default applies to a missing field, a null value or both.");
            }
        }

        private static void ValidateNormalizeStep(TransformationStep step)
        {
            string owner = Owner(step);
            RequireName(step.SourceField, owner + SourceFieldSuffix);
            if (step.Normalizers == null || step.Normalizers.Count == 0)
            {
                throw new TransformationException(owner + " must declare at least one normalizer.");
            }

            for (int index = 0; index < step.Normalizers.Count; index++)
            {
                if (step.Normalizers[index] == NormalizerKind.Unknown)
                {
                    throw new TransformationException(owner + " declares an unknown normalizer at index " + index + ".");
                }
            }
        }

        private static void ValidateSplitStep(TransformationStep step)
        {
            string owner = Owner(step);
            RequireName(step.SourceField, owner + SourceFieldSuffix);
            if (step.Delimiter == null || step.Delimiter.Length == 0)
            {
                throw new TransformationException(owner + " must declare a non-empty delimiter.");
            }

            RequireNames(step.TargetFields, owner + " target fields", false);
        }

        private static void ValidateConcatenateStep(TransformationStep step)
        {
            string owner = Owner(step);
            RequireNames(step.SourceFields, owner + " source fields", false);
            RequireName(step.TargetField, owner + " target field");
            if (step.Separator == null)
            {
                throw new TransformationException(owner + " must declare a separator; use an empty string when none is wanted.");
            }

            if (step.NullHandling == ConcatenateNullHandling.Unknown)
            {
                throw new TransformationException(owner + " must declare how a missing or null value is handled.");
            }
        }

        private static void ValidateUnionStep(TransformationStep step)
        {
            RequireName(step.TableName, Owner(step) + " table name");
        }

        private static void ValidateLookupStep(TransformationStep step)
        {
            string owner = Owner(step);
            RequireName(step.TableName, owner + " table name");
            RequireNames(step.LeftKeyFields, owner + " left key fields", false);
            RequireNames(step.RightKeyFields, owner + " right key fields", false);
            ValidateLookupKeys(step, owner);
            if (step.JoinKind == LookupJoinKind.Unknown)
            {
                throw new TransformationException(owner + " must declare a join kind.");
            }

            if (step.Cardinality == LookupCardinality.Unknown)
            {
                throw new TransformationException(owner + " must declare a lookup cardinality.");
            }

            if (step.RightPrefix == null)
            {
                throw new TransformationException(owner + " must declare a right field prefix; use an empty string when none is wanted.");
            }

            if (step.RightFields != null)
            {
                RequireNames(step.RightFields, owner + " right fields", false);
            }
        }

        private static void ValidateLookupKeys(TransformationStep step, string owner)
        {
            if (step.LeftKeyFields!.Count != step.RightKeyFields!.Count)
            {
                throw new TransformationException(owner + " must declare the same number of left and right key fields.");
            }
        }

        private static void ValidateDistinctStep(TransformationStep step)
        {
            if (step.DistinctFields != null)
            {
                RequireNames(step.DistinctFields, Owner(step) + " distinct fields", true);
            }
        }

        private static void ValidateGroupStep(TransformationStep step)
        {
            string owner = Owner(step);
            if (step.GroupByFields != null)
            {
                RequireNames(step.GroupByFields, owner + " group fields", true);
            }

            RequireList(step.Aggregates, owner + " aggregates");
            if (step.Aggregates!.Count == 0)
            {
                throw new TransformationException(owner + " must declare at least one aggregate.");
            }

            ValidateAggregates(step, owner);
        }

        private static void ValidatePivotStep(TransformationStep step)
        {
            string owner = Owner(step);
            RequireNames(step.KeyFields, owner + " key fields", false);
            RequireName(step.PivotField, owner + " pivot field");
            RequireName(step.ValueField, owner + " value field");
            RequireList(step.PivotColumns, owner + " pivot columns");
            if (step.PivotColumns!.Count == 0)
            {
                throw new TransformationException(owner + " must declare at least one pivot column.");
            }

            ValidatePivotColumns(step, owner);
        }

        private static void ValidateUnpivotStep(TransformationStep step)
        {
            string owner = Owner(step);
            RequireNames(step.KeyFields, owner + " key fields", false);
            RequireNames(step.ValueFields, owner + " value fields", false);
            RequireName(step.TargetField, owner + " name field");
            RequireName(step.ValueField, owner + " value field");
        }

        private static void ValidateSortStep(TransformationStep step)
        {
            string owner = Owner(step);
            RequireList(step.SortKeys, owner + " sort keys");
            if (step.SortKeys!.Count == 0)
            {
                throw new TransformationException(owner + " must declare at least one sort key.");
            }

            for (int index = 0; index < step.SortKeys.Count; index++)
            {
                RequireName(step.SortKeys[index].Field, owner + " sort key field");
            }
        }

        private static string Owner(TransformationStep step)
        {
            return "Step '" + step.Name + "'";
        }

        private static void ValidateCastScale(TransformationStep step, string owner)
        {
            if (step.TargetType == FieldType.Decimal)
            {
                if (step.TargetScale == null || step.TargetScale.Value < 0 || step.TargetScale.Value > 28)
                {
                    throw new TransformationException(owner + " casts to Decimal and must declare a scale from 0 to 28.");
                }
            }
            else if (step.TargetScale != null)
            {
                throw new TransformationException(owner + " declares a scale for a non-Decimal target type.");
            }
        }

        private static void ValidateAggregates(TransformationStep step, string owner)
        {
            HashSet<string> outputs = new HashSet<string>(StringComparer.Ordinal);
            if (step.GroupByFields != null)
            {
                for (int index = 0; index < step.GroupByFields.Count; index++)
                {
                    outputs.Add(step.GroupByFields[index]);
                }
            }

            for (int index = 0; index < step.Aggregates!.Count; index++)
            {
                AggregateSpec aggregate = step.Aggregates[index];
                RequireName(aggregate.OutputField, owner + " aggregate output field");
                if (!outputs.Add(aggregate.OutputField))
                {
                    throw new TransformationException(owner + " outputs the field '" + aggregate.OutputField + "' more than once.");
                }

                if (aggregate.Kind == TransformationAggregateKind.Unknown)
                {
                    throw new TransformationException(owner + " aggregate '" + aggregate.OutputField + "' must declare an aggregate kind.");
                }

                if (aggregate.Kind != TransformationAggregateKind.Count && string.IsNullOrWhiteSpace(aggregate.SourceField))
                {
                    throw new TransformationException(owner + " aggregate '" + aggregate.OutputField + "' of kind " + aggregate.Kind + " must declare a source field.");
                }
            }
        }

        private static void ValidatePivotColumns(TransformationStep step, string owner)
        {
            HashSet<string> values = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> targets = new HashSet<string>(StringComparer.Ordinal);
            if (step.KeyFields != null)
            {
                for (int index = 0; index < step.KeyFields.Count; index++)
                {
                    targets.Add(step.KeyFields[index]);
                }
            }

            for (int index = 0; index < step.PivotColumns!.Count; index++)
            {
                PivotColumnSpec column = step.PivotColumns[index];
                if (column.Value == null)
                {
                    throw new TransformationException(owner + " pivot column " + index + " has no value.");
                }

                RequireName(column.TargetField, owner + " pivot target field");
                if (!values.Add(column.Value))
                {
                    throw new TransformationException(owner + " maps pivot value '" + column.Value + "' more than once.");
                }

                if (!targets.Add(column.TargetField))
                {
                    throw new TransformationException(owner + " pivot target field '" + column.TargetField + "' collides with another output field.");
                }
            }
        }

        private static void ValidateCondition(ConditionSpec condition, string owner)
        {
            switch (condition.Kind)
            {
                case ConditionNodeKind.Comparison:
                    ValidateComparisonCondition(condition, owner);
                    break;
                case ConditionNodeKind.NullCheck:
                    RequireName(condition.FactField, owner + " condition fact field");
                    break;
                case ConditionNodeKind.Not:
                    ValidateNotCondition(condition, owner);
                    break;
                case ConditionNodeKind.All:
                case ConditionNodeKind.Any:
                    ValidateChildConditions(condition, owner);
                    break;
                default:
                    throw new TransformationException(owner + " condition has unknown node kind " + condition.Kind + ".");
            }
        }

        private static void ValidateComparisonCondition(ConditionSpec condition, string owner)
        {
            RequireName(condition.FactField, owner + " condition fact field");
            if (condition.Operator == null)
            {
                throw new TransformationException(owner + " comparison must declare an operator.");
            }

            if (condition.Value == null)
            {
                throw new TransformationException(owner + " comparison must declare a value.");
            }
        }

        private static void ValidateNotCondition(ConditionSpec condition, string owner)
        {
            if (condition.Children == null || condition.Children.Count != 1)
            {
                throw new TransformationException(owner + " Not condition must have exactly one child.");
            }

            ValidateCondition(condition.Children[0], owner);
        }

        private static void ValidateChildConditions(ConditionSpec condition, string owner)
        {
            if (condition.Children == null || condition.Children.Count == 0)
            {
                throw new TransformationException(owner + " " + condition.Kind + " condition must have at least one child.");
            }

            for (int index = 0; index < condition.Children.Count; index++)
            {
                ConditionSpec child = condition.Children[index];
                if (child == null)
                {
                    throw new TransformationException(owner + " condition contains a null child.");
                }

                ValidateCondition(child, owner);
            }
        }
    }
}
