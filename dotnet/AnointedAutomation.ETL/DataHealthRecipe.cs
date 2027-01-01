// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AnointedAutomation.ETL
{
    /// <summary>A regex format rule applied to one field of the health source.</summary>
    public sealed class DataHealthFormatRule
    {
        /// <summary>Gets or sets the field to check.</summary>
        [JsonPropertyOrder(1)]
        public string Field { get; set; } = string.Empty;

        /// <summary>Gets or sets the regular expression the value must match.</summary>
        [JsonPropertyOrder(2)]
        public string Pattern { get; set; } = string.Empty;

        /// <summary>Gets or sets the stable rule id reported for a mismatch.</summary>
        [JsonPropertyOrder(0)]
        public string RuleId { get; set; } = string.Empty;
    }

    /// <summary>One field and weight used to score probable duplicates through Matching.</summary>
    public sealed class DataHealthMatchField
    {
        /// <summary>Gets or sets the field to compare.</summary>
        [JsonPropertyOrder(0)]
        public string Field { get; set; } = string.Empty;

        /// <summary>Gets or sets the field weight greater than zero.</summary>
        [JsonPropertyOrder(1)]
        public double Weight { get; set; }
    }

    /// <summary>One reference rule: values of <see cref="FromField"/> must exist in a key field of another object.</summary>
    public sealed class DataHealthReferenceRule
    {
        /// <summary>Gets or sets the referencing field on the health source.</summary>
        [JsonPropertyOrder(0)]
        public string FromField { get; set; } = string.Empty;

        /// <summary>Gets or sets the referenced object name; the recipe object name means the same source.</summary>
        [JsonPropertyOrder(1)]
        public string ToObject { get; set; } = string.Empty;

        /// <summary>Gets or sets the referenced key field.</summary>
        [JsonPropertyOrder(2)]
        public string ToField { get; set; } = string.Empty;
    }

    /// <summary>An inclusive date range rule; values outside it are date outliers.</summary>
    public sealed class DataHealthDateRangeRule
    {
        /// <summary>Gets or sets the date field.</summary>
        [JsonPropertyOrder(0)]
        public string Field { get; set; } = string.Empty;

        /// <summary>Gets or sets the inclusive minimum date, or null for no lower bound.</summary>
        [JsonPropertyOrder(1)]
        public DateTimeOffset? Min { get; set; }

        /// <summary>Gets or sets the inclusive maximum date, or null for no upper bound.</summary>
        [JsonPropertyOrder(2)]
        public DateTimeOffset? Max { get; set; }
    }

    /// <summary>An inclusive amount range rule; values outside it are amount outliers.</summary>
    public sealed class DataHealthAmountRangeRule
    {
        /// <summary>Gets or sets the amount field.</summary>
        [JsonPropertyOrder(0)]
        public string Field { get; set; } = string.Empty;

        /// <summary>Gets or sets the inclusive minimum amount, or null for no lower bound.</summary>
        [JsonPropertyOrder(1)]
        public decimal? Min { get; set; }

        /// <summary>Gets or sets the inclusive maximum amount, or null for no upper bound.</summary>
        [JsonPropertyOrder(2)]
        public decimal? Max { get; set; }
    }

    /// <summary>A versioned, serializable, read-only data health plan. It has no target and declares no writes.</summary>
    public sealed class DataHealthRecipe
    {
        private const string HealthNullSuffix = " is null.";
        private const string Prefix = "Health recipe ";
        private const string ReferencePrefix = "reference ";

        /// <summary>The only recipe plan version this engine accepts.</summary>
        public const string SupportedDataHealthPlanVersion = "1.0";

        private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
        {
            WriteIndented = false,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        /// <summary>Gets or sets the recipe contract version; must be <see cref="SupportedDataHealthPlanVersion"/>.</summary>
        [JsonPropertyOrder(0)]
        public string PlanVersion { get; set; } = string.Empty;

        /// <summary>Gets or sets the recipe name.</summary>
        [JsonPropertyOrder(1)]
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the source object name, which must match the source schema name.</summary>
        [JsonPropertyOrder(2)]
        public string ObjectName { get; set; } = string.Empty;

        /// <summary>Gets or sets the key fields for exact duplicate detection.</summary>
        [JsonPropertyOrder(3)]
        public List<string>? KeyFields { get; set; }

        /// <summary>Gets or sets fields that must be present and non-whitespace.</summary>
        [JsonPropertyOrder(4)]
        public List<string>? RequiredFields { get; set; }

        /// <summary>Gets or sets the regex format checks.</summary>
        [JsonPropertyOrder(5)]
        public List<DataHealthFormatRule>? FormatChecks { get; set; }

        /// <summary>Gets or sets the weighted fields for probable duplicate scoring through Matching. Probable duplicate comparison is blocked by the first field's normalized value; rows with a blank value for that field have no block key and are not compared. Pairs that do not share a block key are not compared.</summary>
        [JsonPropertyOrder(6)]
        public List<DataHealthMatchField>? MatchFields { get; set; }

        /// <summary>Gets or sets the minimum matching score in [0, 1] for a probable duplicate pair.</summary>
        [JsonPropertyOrder(7)]
        public double? MatchThreshold { get; set; }

        /// <summary>Gets or sets the ambiguity margin in [0, 1] for Matching.</summary>
        [JsonPropertyOrder(8)]
        public double? MatchAmbiguityMargin { get; set; }

        /// <summary>Gets or sets whether probable duplicate comparison ignores case.</summary>
        [JsonPropertyOrder(9)]
        public bool MatchIgnoreCase { get; set; } = true;

        /// <summary>Gets or sets the orphaned reference checks.</summary>
        [JsonPropertyOrder(10)]
        public List<DataHealthReferenceRule>? References { get; set; }

        /// <summary>Gets or sets the date range outlier checks.</summary>
        [JsonPropertyOrder(11)]
        public List<DataHealthDateRangeRule>? DateRanges { get; set; }

        /// <summary>Gets or sets the amount range outlier checks.</summary>
        [JsonPropertyOrder(12)]
        public List<DataHealthAmountRangeRule>? AmountRanges { get; set; }

        /// <summary>Validates the recipe structure without reading any data.</summary>
        /// <exception cref="DataHealthException">The recipe is invalid; the message names the problem.</exception>
        public void Validate()
        {
            if (!string.Equals(PlanVersion, SupportedDataHealthPlanVersion, StringComparison.Ordinal))
            {
                throw new DataHealthException("The health recipe plan version '" + PlanVersion + "' is not supported; the supported version is '" + SupportedDataHealthPlanVersion + "'.");
            }

            if (string.IsNullOrWhiteSpace(Name))
            {
                throw new DataHealthException("The health recipe name must not be empty.");
            }

            if (string.IsNullOrWhiteSpace(ObjectName))
            {
                throw new DataHealthException("The health recipe object name must not be empty.");
            }

            ValidateNames(KeyFields, "key fields", false);
            ValidateNames(RequiredFields, "required fields", false);
            ValidateFormatChecks();
            ValidateMatch();
            ValidateReferences();
            ValidateDateRanges();
            ValidateAmountRanges();
        }

        /// <summary>Serializes the validated recipe to JSON.</summary>
        /// <returns>The recipe JSON.</returns>
        public string ToJson()
        {
            Validate();
            return JsonSerializer.Serialize(this, SerializerOptions);
        }

        /// <summary>Reads a recipe from JSON and validates it.</summary>
        /// <param name="json">Recipe JSON.</param>
        /// <returns>The validated recipe.</returns>
        public static DataHealthRecipe FromJson(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            DataHealthRecipe? recipe = JsonSerializer.Deserialize<DataHealthRecipe>(json, SerializerOptions);
            if (recipe == null)
            {
                throw new DataHealthException("The health recipe JSON did not contain a recipe.");
            }

            recipe.Validate();
            return recipe;
        }

        private void ValidateFormatChecks()
        {
            if (FormatChecks == null)
            {
                return;
            }

            for (int index = 0; index < FormatChecks.Count; index++)
            {
                DataHealthFormatRule rule = FormatChecks[index];
                if (rule == null)
                {
                    throw new DataHealthException(Prefix + "format check " + index + HealthNullSuffix);
                }

                RequireName(rule.Field, "format check " + index + " field");
                RequireName(rule.RuleId, "format check " + index + " rule id");
                RequireName(rule.Pattern, "format check '" + rule.RuleId + "' pattern");
            }
        }

        private void ValidateMatch()
        {
            if (MatchFields == null)
            {
                return;
            }

            if (MatchFields.Count == 0)
            {
                throw new DataHealthException(Prefix + "match fields must contain at least one field when declared.");
            }

            RequireScore(MatchThreshold, "match threshold");
            RequireScore(MatchAmbiguityMargin, "match ambiguity margin");
            ValidateMatchFields();
        }

        private static void RequireScore(double? value, string owner)
        {
            if (value == null || !double.IsFinite(value.Value) || value.Value < 0.0 || value.Value > 1.0)
            {
                throw new DataHealthException(Prefix + "" + owner + " must be declared and in [0, 1].");
            }
        }

        private void ValidateMatchFields()
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < MatchFields!.Count; index++)
            {
                DataHealthMatchField field = MatchFields[index];
                if (field == null)
                {
                    throw new DataHealthException(Prefix + "match field " + index + HealthNullSuffix);
                }

                RequireName(field.Field, "match field " + index);
                if (!seen.Add(field.Field))
                {
                    throw new DataHealthException(Prefix + "match field '" + field.Field + "' is declared more than once.");
                }

                if (!double.IsFinite(field.Weight) || field.Weight <= 0.0)
                {
                    throw new DataHealthException(Prefix + "match field '" + field.Field + "' must have a finite weight greater than zero.");
                }
            }
        }

        private void ValidateReferences()
        {
            if (References == null)
            {
                return;
            }

            for (int index = 0; index < References.Count; index++)
            {
                DataHealthReferenceRule rule = References[index];
                if (rule == null)
                {
                    throw new DataHealthException(Prefix + ReferencePrefix + index + HealthNullSuffix);
                }

                RequireName(rule.FromField, ReferencePrefix + index + " from field");
                RequireName(rule.ToObject, ReferencePrefix + index + " to object");
                RequireName(rule.ToField, ReferencePrefix + index + " to field");
            }
        }

        private void ValidateDateRanges()
        {
            if (DateRanges == null)
            {
                return;
            }

            for (int index = 0; index < DateRanges.Count; index++)
            {
                DataHealthDateRangeRule rule = DateRanges[index];
                if (rule == null)
                {
                    throw new DataHealthException(Prefix + "date range " + index + HealthNullSuffix);
                }

                RequireName(rule.Field, "date range " + index + " field");
                if (rule.Min == null && rule.Max == null)
                {
                    throw new DataHealthException(Prefix + "date range for '" + rule.Field + "' must declare a minimum or a maximum.");
                }

                if (rule.Min != null && rule.Max != null && rule.Min.Value > rule.Max.Value)
                {
                    throw new DataHealthException(Prefix + "date range for '" + rule.Field + "' has a minimum after its maximum.");
                }
            }
        }

        private void ValidateAmountRanges()
        {
            if (AmountRanges == null)
            {
                return;
            }

            for (int index = 0; index < AmountRanges.Count; index++)
            {
                DataHealthAmountRangeRule rule = AmountRanges[index];
                if (rule == null)
                {
                    throw new DataHealthException(Prefix + "amount range " + index + HealthNullSuffix);
                }

                RequireName(rule.Field, "amount range " + index + " field");
                if (rule.Min == null && rule.Max == null)
                {
                    throw new DataHealthException(Prefix + "amount range for '" + rule.Field + "' must declare a minimum or a maximum.");
                }

                if (rule.Min != null && rule.Max != null && rule.Min.Value > rule.Max.Value)
                {
                    throw new DataHealthException(Prefix + "amount range for '" + rule.Field + "' has a minimum above its maximum.");
                }
            }
        }

        private static void ValidateNames(IReadOnlyList<string>? names, string owner, bool requireList)
        {
            if (names == null)
            {
                if (requireList)
                {
                    throw new DataHealthException(Prefix + "" + owner + " must be specified.");
                }

                return;
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < names.Count; index++)
            {
                RequireName(names[index], owner + " entry " + index);
                if (!seen.Add(names[index]))
                {
                    throw new DataHealthException(Prefix + "" + owner + " names '" + names[index] + "' more than once.");
                }
            }
        }

        private static void RequireName(string? value, string owner)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new DataHealthException(Prefix + "" + owner + " must not be empty.");
            }
        }
    }

    /// <summary>Raised when a data health recipe or report run is invalid.</summary>
    public sealed class DataHealthException : Exception
    {
        /// <summary>Creates an exception.</summary>
        /// <param name="message">Clear message that never contains raw personal values.</param>
        public DataHealthException(string message) : base(message)
        {
        }
    }
}
