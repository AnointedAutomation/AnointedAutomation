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
