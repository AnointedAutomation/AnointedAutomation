// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{
    /// <summary>
    /// A typed field value carried through ETL without lossy string coercion.
    /// </summary>
    public sealed class FieldValue
    {
        private FieldValue(FieldValueKind kind, object? value)
        {
            Kind = kind;
            Value = value;
        }

        /// <summary>Gets the kind.</summary>
        public FieldValueKind Kind { get; }

        /// <summary>Gets the raw value; null for Null/Absent.</summary>
        public object? Value { get; }

        /// <summary>An absent field (not present in source).</summary>
        public static FieldValue Absent() => new FieldValue(FieldValueKind.Absent, null);

        /// <summary>A binary value.</summary>
        public static FieldValue FromBinary(byte[] value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return new FieldValue(FieldValueKind.Binary, (byte[])value.Clone());
        }

        /// <summary>A boolean value.</summary>
        public static FieldValue FromBoolean(bool value) => new FieldValue(FieldValueKind.Boolean, value);

        /// <summary>A UTC/offset timestamp value.</summary>
        public static FieldValue FromDateTimeOffset(DateTimeOffset value) => new FieldValue(FieldValueKind.DateTimeOffset, value);

        /// <summary>A decimal value.</summary>
        public static FieldValue FromDecimal(decimal value) => new FieldValue(FieldValueKind.Decimal, value);

        /// <summary>A double value.</summary>
        public static FieldValue FromDouble(double value) => new FieldValue(FieldValueKind.Double, value);

        /// <summary>A long integer value.</summary>
        public static FieldValue FromInt64(long value) => new FieldValue(FieldValueKind.Int64, value);

        /// <summary>A JSON object/array value.</summary>
        public static FieldValue FromJson(JsonNode value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return new FieldValue(FieldValueKind.Json, value.DeepClone());
        }

        /// <summary>A MongoDB ObjectId value.</summary>
        public static FieldValue FromObjectId(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) { throw new ArgumentException("value is required.", nameof(value)); }
            return new FieldValue(FieldValueKind.ObjectId, value);
        }

        /// <summary>A string value (may be empty).</summary>
        public static FieldValue FromString(string value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return new FieldValue(FieldValueKind.String, value);
        }

        /// <summary>A null field.</summary>
        public static FieldValue Null() => new FieldValue(FieldValueKind.Null, null);

        /// <summary>Returns a stable diagnostic string without secrets.</summary>
        public override string ToString()
        {
            return Kind switch
            {
                FieldValueKind.Absent => "<absent>",
                FieldValueKind.Null => "<null>",
                FieldValueKind.Binary => "<binary:" + ((byte[])Value!).Length.ToString(CultureInfo.InvariantCulture) + ">",
                FieldValueKind.Decimal => ((decimal)Value!).ToString(CultureInfo.InvariantCulture),
                FieldValueKind.DateTimeOffset => ((DateTimeOffset)Value!).ToString("o", CultureInfo.InvariantCulture),
                FieldValueKind.String => (string)Value!,
                FieldValueKind.Boolean => ((bool)Value!) ? "true" : "false",
                FieldValueKind.Int64 => ((long)Value!).ToString(CultureInfo.InvariantCulture),
                FieldValueKind.ObjectId => (string)Value!,
                FieldValueKind.Double => ((double)Value!).ToString("R", CultureInfo.InvariantCulture),
                FieldValueKind.Json => ((JsonNode)Value!).ToJsonString(),
                _ => "<unknown>"
            };
        }
    }
}
