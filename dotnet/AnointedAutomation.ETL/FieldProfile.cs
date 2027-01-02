// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace AnointedAutomation.ETL
{

    /// <summary>One discovered field: provider type, provider-neutral type and provider metadata.</summary>
    public sealed class FieldProfile
    {
        /// <summary>Creates a field profile.</summary>
        /// <param name="spec">Field values.</param>
        public FieldProfile(FieldProfileSpec spec)
        {
            if (spec == null) { throw new ArgumentNullException(nameof(spec)); }
            if (string.IsNullOrWhiteSpace(spec.Name)) { throw new ArgumentException("The field name must not be empty.", nameof(spec)); }
            if (spec.Type == FieldType.Unknown) { throw new ArgumentException("The field type must be specified for '" + spec.Name + "'.", nameof(spec)); }
            if (string.IsNullOrWhiteSpace(spec.NativeType)) { throw new ArgumentException("The native type must be specified for '" + spec.Name + "'.", nameof(spec)); }
            if (spec.MaxLength != null && spec.MaxLength.Value < 1) { throw new ArgumentOutOfRangeException(nameof(spec), "The maximum length of '" + spec.Name + "' must be at least 1."); }
            if (spec.ProviderMetadata == null) { throw new ArgumentNullException(nameof(spec), "The provider metadata must be supplied; use an empty dictionary when the provider has none."); }
            ValidateNumericShape(spec);
            ValidateTimeZoneShape(spec);

            IdentifierCaseInsensitive = spec.IdentifierCaseInsensitive;
            IsArray = spec.IsArray;
            MaxLength = spec.MaxLength;
            Name = spec.Name;
            NativeType = spec.NativeType;
            Nullable = spec.Nullable;
            Precision = spec.Precision;
            ProviderMetadata = CopyMetadata(spec.ProviderMetadata, spec.Name);
            Scale = spec.Scale;
            TimeZone = spec.TimeZone;
            Type = spec.Type;
        }

        /// <summary>Gets whether the provider compares this identifier without case.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public bool IdentifierCaseInsensitive { get; }

        /// <summary>Gets whether the field holds a list of values.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public bool IsArray { get; }

        /// <summary>Gets the maximum length for text/binary, or null when the provider has no limit.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public int? MaxLength { get; }

        /// <summary>Gets the field name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>Gets the provider type name exactly as the provider reports it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string NativeType { get; }

        /// <summary>Gets whether the field accepts null.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool Nullable { get; }

        /// <summary>Gets the total decimal digits, or null when the provider declares no precision.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public int? Precision { get; }

        /// <summary>Gets provider-specific metadata (collation, storage class, and so on); never evaluated.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public IReadOnlyDictionary<string, string> ProviderMetadata { get; }

        /// <summary>Gets the decimal scale, or null when the provider declares none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public int? Scale { get; }

        /// <summary>Gets the declared time zone identifier of a datetime field, or null when the provider declares none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        public string? TimeZone { get; }

        /// <summary>Gets the provider-neutral type.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public FieldType Type { get; }

        private static IReadOnlyDictionary<string, string> CopyMetadata(IReadOnlyDictionary<string, string> metadata, string fieldName)
        {
            Dictionary<string, string> copy = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> pair in metadata)
            {
                if (string.IsNullOrWhiteSpace(pair.Key)) { throw new ArgumentException("The provider metadata of '" + fieldName + "' has an empty key.", nameof(metadata)); }
                if (pair.Value == null) { throw new ArgumentException("The provider metadata key '" + pair.Key + "' of '" + fieldName + "' has no value.", nameof(metadata)); }
                copy.Add(pair.Key, pair.Value);
            }

            return new ReadOnlyDictionary<string, string>(copy);
        }

        private static void ValidateNumericShape(FieldProfileSpec spec)
        {
            if (spec.Type == FieldType.Decimal)
            {
                ValidateDecimalShape(spec);
                return;
            }

            if (spec.Scale != null) { throw new ArgumentException("Scale is only valid for Decimal field '" + spec.Name + "'.", nameof(spec)); }
            if (spec.Precision != null) { throw new ArgumentException("Precision is only valid for Decimal field '" + spec.Name + "'.", nameof(spec)); }
        }

        private static void ValidateTimeZoneShape(FieldProfileSpec spec)
        {
            if (spec.TimeZone == null) { return; }
            if (spec.Type != FieldType.DateTimeUtc) { throw new ArgumentException("TimeZone is only valid for DateTimeUtc field '" + spec.Name + "'.", nameof(spec)); }
            if (string.IsNullOrWhiteSpace(spec.TimeZone)) { throw new ArgumentException("The time zone of '" + spec.Name + "' must not be empty; use null when it is not declared.", nameof(spec)); }
        }

        private static void ValidateDecimalShape(FieldProfileSpec spec)
        {
            if (spec.Scale == null || spec.Scale.Value < 0 || spec.Scale.Value > 28) { throw new ArgumentOutOfRangeException(nameof(spec), "Decimal field '" + spec.Name + "' requires a scale from 0 to 28."); }
            if (spec.Precision == null) { return; }
            if (spec.Precision.Value < 1) { throw new ArgumentOutOfRangeException(nameof(spec), "Decimal field '" + spec.Name + "' requires a precision of at least 1 when it is declared."); }
            if (spec.Scale.Value > spec.Precision.Value) { throw new ArgumentOutOfRangeException(nameof(spec), "Decimal field '" + spec.Name + "' has a scale larger than its precision."); }
        }
    }
}
