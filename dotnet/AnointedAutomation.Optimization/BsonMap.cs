// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Copyright 2026 Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE).
// Coded by Alexander Fields https://www.alexanderfields.me
// Standardization primitive (#2 of the 2026-07-30 backend duplication audit): typed, null-safe
// BsonDocument field accessors replacing the ~500 hand-rolled "doc["x"].AsString / .AsInt32" reads
// (each with its own TryGetValue + BsonNull guard) scattered across the repositories. Every getter
// returns the supplied default when the element is missing, BsonNull, or the wrong type, so a mapping
// never throws on a partially-populated document.
//
// This is the ONE implementation of the shared accessors (#798). AnointedAutomation.Repository.Mongo
// referenced its own copy in AnointedAutomation.Repository.Mongo.Bson.BsonValueExtensions; that copy is
// gone and the package now uses these (the Repository.Mongo tests pinned the behaviour, so it won):
//   * Narrowing (Int64 -> int, double -> long/int, Decimal128 -> integral) is range-checked: overflow,
//     NaN and infinity yield the fallback/null, never a wrapped value.
//   * Integral values are never routed through double, so ids above 2^53 survive GetNumberAsStringOrNull.
//   * BsonNull is never rendered as the text "BsonNull".
//   * String number parsing is culture-invariant.
// The three numeric helpers below (AsInt64TruncOrNull, AsInt32TruncOrNull, TruncToInt64) are internal-shared with
// AnointedAutomation.Repository.Mongo (InternalsVisibleTo) so its Mongo-specific readers call this copy instead of
// carrying one of their own.

using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AnointedAutomation.Optimization.Logging;
using MongoDB.Bson;

namespace AnointedAutomation.Optimization
{
    /// <summary>
    /// Null-safe extension accessors for <see cref="BsonDocument"/> / <see cref="BsonValue"/> fields.
    /// </summary>
    public static class BsonMap
    {

        /// <summary>A BSON boolean; otherwise <paramref name="fallback"/>.</summary>
        public static bool AsBooleanOr(this BsonValue? value, bool fallback = false) =>
            value != null && value.IsBoolean ? value.AsBoolean : fallback;

        /// <summary>
        /// Long from Int64, Int32, Double (truncated, range-checked) or a string parsed with <see cref="NumberStyles.Integer"/>
        /// invariant; <paramref name="fallback"/> otherwise (C# null, BsonNull, Decimal128, non-finite, overflow).
        /// </summary>
        public static long AsInt64Or(this BsonValue? value, long fallback = 0)
        {
            long? n = value.AsInt64TruncOrNull(includeDecimal128: false);
            if (n.HasValue)
            {
                return n.Value;
            }

            return value != null && value.IsString
                && long.TryParse(value.AsString, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed)
                ? parsed
                : fallback;
        }

        /// <summary>A BSON date as UTC; otherwise null.</summary>
        public static DateTime? AsNullableUtcDateTime(this BsonValue? value) =>
            value != null && value.IsValidDateTime ? value.ToUniversalTime() : (DateTime?)null;

        // ================================================================== value level

        /// <summary>
        /// Text of a value: null for C# null or BsonNull; a string's value; any other value's
        /// <see cref="object.ToString()"/> (as <c>BsonValue</c> overrides it).
        /// </summary>
        public static string? AsStringOrNull(this BsonValue? value)
        {
            if (value == null || value.IsBsonNull)
            {
                return null;
            }

            return value.IsString ? value.AsString : value.ToString();
        }

        /// <summary>A BSON boolean, or a string accepted by <see cref="bool.TryParse(string, out bool)"/>; otherwise null.</summary>
        public static bool? GetBoolCoercedOrNull(this BsonDocument? doc, string name)
        {
            BsonValue? value = ValueOrNull(doc, name);
            if (value == null)
            {
                return null;
            }

            if (value.IsBoolean)
            {
                return value.AsBoolean;
            }

            return value.IsString && bool.TryParse(value.AsString, out bool parsed) ? parsed : (bool?)null;
        }

        // ================================================================== bool / date (document)

        /// <summary>A BSON boolean; otherwise <paramref name="fallback"/>.</summary>
        public static bool GetBoolOr(this BsonDocument? doc, string name, bool fallback = false) =>
            ValueOrNull(doc, name).AsBooleanOr(fallback);

        /// <summary>A BSON date as UTC; otherwise <paramref name="fallback"/>.</summary>
        public static DateTime GetDateTimeOr(this BsonDocument? doc, string name, DateTime fallback)
        {
            DateTime? value = ValueOrNull(doc, name).AsNullableUtcDateTime();
            return value != null ? value.Value : fallback;
        }

        /// <summary>
        /// Two-key (<see cref="FirstPresent"/>) double: numeric as-is, or a string TRIMMED and parsed with
        /// <see cref="NumberStyles.Any"/> invariant; <paramref name="fallback"/> when missing, BsonNull or unparseable.
        /// </summary>
        public static double GetDoubleCoercedOr(this BsonDocument? doc, string primaryName, string fallbackName, double fallback = 0)
        {
            BsonValue? value = FirstPresent(doc, primaryName, fallbackName);
            if (value == null || value.IsBsonNull)
            {
                return fallback;
            }

            if (value.IsNumeric)
            {
                return value.ToDouble();
            }

            return value.IsString
                && double.TryParse(value.AsString.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double parsed)
                ? parsed
                : fallback;
        }

        /// <summary>
        /// Numeric as double, or a string parsed with <paramref name="styles"/> under <paramref name="provider"/> (null means
        /// invariant); null when missing, BsonNull or unparseable.
        /// </summary>
        public static double? GetDoubleCoercedOrNull(this BsonDocument? doc, string name, NumberStyles styles = NumberStyles.Float, IFormatProvider? provider = null)
        {
            BsonValue? value = ValueOrNull(doc, name);
            if (value == null)
            {
                return null;
            }

            if (value.IsNumeric)
            {
                return value.ToDouble();
            }

            // A null provider is the documented default (invariant culture), so this is a stated default and not a
            // missing value.
            IFormatProvider format = CultureInfo.InvariantCulture;
            if (provider != null)
            {
                format = provider;
            }

            return value.IsString
                && double.TryParse(value.AsString, styles, format, out double parsed)
                ? parsed
                : (double?)null;
        }

        /// <summary>Numeric element (any BSON numeric type) as double; <paramref name="fallback"/> otherwise.</summary>
        public static double GetDoubleOr(this BsonDocument? doc, string name, double fallback = 0)
        {
            BsonValue? value = ValueOrNull(doc, name);
            return value != null && value.IsNumeric ? value.ToDouble() : fallback;
        }

        // ================================================================== numbers (document)

        // The "Or" members take the caller's fallback as part of their contract: a miss returns exactly that argument,
        // so no value is invented here. The call site states the default it wants, or it calls the "OrNull" member.

        /// <summary>
        /// Numeric element (Int32, Int64, Double truncated, Decimal128 truncated) as int; <paramref name="fallback"/> when
        /// missing, non-numeric, non-finite, or OUT OF int RANGE (legacy code wrapped silently; this does not).
        /// </summary>
        public static int GetIntOr(this BsonDocument? doc, string name, int fallback = 0)
        {
            int? value = ValueOrNull(doc, name).AsInt32TruncOrNull(includeDecimal128: true);
            return value != null ? value.Value : fallback;
        }

        /// <summary>
        /// Numeric element (Int32, Int64, Double truncated, Decimal128 truncated) as long; <paramref name="fallback"/> when
        /// missing, non-numeric, non-finite or out of long range.
        /// </summary>
        public static long GetLongOr(this BsonDocument? doc, string name, long fallback = 0)
        {
            long? value = ValueOrNull(doc, name).AsInt64TruncOrNull(includeDecimal128: true);
            return value != null ? value.Value : fallback;
        }

        /// <summary>A BSON date as UTC; otherwise null.</summary>
        public static DateTime? GetNullableDateTime(this BsonDocument? doc, string name) =>
            ValueOrNull(doc, name).AsNullableUtcDateTime();

        /// <summary>
        /// A numeric element rendered as its integral invariant string: Int32/Int64 exactly (no double round-trip, so ids
        /// above 2^53 survive), Double/Decimal128 truncated toward zero (null when non-finite or out of long range).
        /// Missing, BsonNull, strings and other types give null.
        /// </summary>
        public static string? GetNumberAsStringOrNull(this BsonDocument? doc, string name)
        {
            long? n = ValueOrNull(doc, name).AsInt64TruncOrNull(includeDecimal128: true);
            return n.HasValue ? n.Value.ToString(CultureInfo.InvariantCulture) : null;
        }

        // ================================================================== strings (document)

        /// <summary>The element when it is a BSON string; otherwise <paramref name="fallback"/>.</summary>
        [return: NotNullIfNotNull(nameof(fallback))]
        public static string? GetStringOr(this BsonDocument? doc, string name, string? fallback = "")
        {
            BsonValue? value = ValueOrNull(doc, name);
            return value != null && value.IsString ? value.AsString : fallback;
        }

        /// <summary>The element when it is a BSON string (untrimmed, "" kept); otherwise null.</summary>
        public static string? GetStringOrNull(this BsonDocument? doc, string name) =>
            doc.GetStringOr(name, null);

        /// <summary>A BSON string trimmed, with a blank result collapsed to null; otherwise null.</summary>
        public static string? GetTrimmedStringOrNull(this BsonDocument? doc, string name) =>
            TrimmedOrNull(ValueOrNull(doc, name));

        /// <summary>
        /// Two-key variant of <see cref="GetTrimmedStringOrNull(BsonDocument, string)"/>: the FIRST PRESENT key wins even
        /// when its value is BsonNull or non-string (the fallback key is consulted only when the primary is absent).
        /// </summary>
        public static string? GetTrimmedStringOrNull(this BsonDocument? doc, string primaryName, string fallbackName) =>
            TrimmedOrNull(FirstPresent(doc, primaryName, fallbackName));
        // ================================================================== presence

        /// <summary>True when <paramref name="doc"/> is non-null and the element exists and is not BsonNull.</summary>
        public static bool Has([NotNullWhen(true)] this BsonDocument? doc, string name) =>
            doc != null
            && doc.TryGetValue(name, out BsonValue value)
            && value != null
            && !value.IsBsonNull;

        /// <summary>
        /// <see cref="AsInt64TruncOrNull"/> narrowed to an int: null when the value is non-numeric, non-finite or outside
        /// the int range (it never wraps).
        /// </summary>
        /// <param name="value">The value to read, or null.</param>
        /// <param name="includeDecimal128">True to accept a Decimal128 (truncated); false to treat it as non-numeric.</param>
        /// <returns>The value truncated toward zero when it fits in an int; otherwise null.</returns>
        internal static int? AsInt32TruncOrNull(this BsonValue? value, bool includeDecimal128)
        {
            long? n = value.AsInt64TruncOrNull(includeDecimal128);
            return n.HasValue && n.Value >= int.MinValue && n.Value <= int.MaxValue ? (int)n.Value : (int?)null;
        }

        /// <summary>
        /// Tolerant numeric read: null (never an exception) for a missing value, a non-numeric type, a non-finite
        /// number, or a value outside the long range, including a Decimal128 that overflows decimal. A Decimal128
        /// outside the decimal range is logged as a Warning.
        /// </summary>
        /// <param name="value">The value to read, or null.</param>
        /// <param name="includeDecimal128">True to accept a Decimal128 (truncated); false to treat it as non-numeric.</param>
        /// <returns>The value truncated toward zero when it fits in a long; otherwise null.</returns>
        internal static long? AsInt64TruncOrNull(this BsonValue? value, bool includeDecimal128)
        {
            if (value == null)
            {
                return null;
            }

            if (value.IsInt64)
            {
                return value.AsInt64;
            }

            if (value.IsInt32)
            {
                return value.AsInt32;
            }

            if (value.IsDouble)
            {
                return TruncToInt64(value.AsDouble);
            }

            if (includeDecimal128 && value.IsDecimal128)
            {
                return DecimalToInt64(value.AsDecimal128);
            }

            return null;
        }

        /// <summary>
        /// Truncates a double toward zero when it is finite and fits in a long; null for NaN, infinity or long overflow.
        /// </summary>
        /// <param name="d">The double to truncate.</param>
        /// <returns>The truncated long, or null when the value is non-finite or out of long range.</returns>
        internal static long? TruncToInt64(double d)
        {
            if (double.IsNaN(d) || double.IsInfinity(d))
            {
                return null;
            }

            double t = Math.Truncate(d);
            if (t < -9223372036854775808.0 || t >= 9223372036854775808.0)
            {
                return null;
            }

            return (long)t;
        }

        private static long? DecimalToInt64(Decimal128 d)
        {
            if (Decimal128.IsNaN(d) || Decimal128.IsInfinity(d))
            {
                return null;
            }

            decimal m;
            try
            {
                m = Decimal128.ToDecimal(d);
            }
            catch (OverflowException ex)
            {
                LogMessage.Warning("BsonMap: a Decimal128 value is outside the decimal range, so it has no integer value.", ex);
                return null;
            }

            decimal t = decimal.Truncate(m);
            return t >= long.MinValue && t <= long.MaxValue ? (long)t : (long?)null;
        }

        /// <summary>
        /// The value of the primary key when it EXISTS (even BsonNull), else of the fallback key when it exists, else null.
        /// </summary>
        private static BsonValue? FirstPresent(BsonDocument? doc, string primaryName, string fallbackName)
        {
            if (doc == null)
            {
                return null;
            }

            if (doc.TryGetValue(primaryName, out BsonValue p))
            {
                return p;
            }

            return doc.TryGetValue(fallbackName, out BsonValue c) ? c : null;
        }

        /// <summary>A string trimmed and collapsed to null when blank; null for any other value type, BsonNull or C# null.</summary>
        private static string? TrimmedOrNull(BsonValue? value)
        {
            if (value == null || value.IsBsonNull || !value.IsString)
            {
                return null;
            }

            string s = value.AsString.Trim();
            return s.Length == 0 ? null : s;
        }

        // ================================================================== helpers

        /// <summary>The element when present and not BsonNull; otherwise null. Null doc gives null.</summary>
        private static BsonValue? ValueOrNull(BsonDocument? doc, string name) =>
            doc.Has(name) ? doc[name] : null;
    }
}
