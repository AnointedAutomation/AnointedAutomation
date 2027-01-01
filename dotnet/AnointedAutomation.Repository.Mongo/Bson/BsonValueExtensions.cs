// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// Lenient, never-throwing BsonDocument / BsonValue readers. The public shared accessors (Has, GetStringOr, GetIntOr,
// GetLongOr, GetDoubleOr, GetBoolOr, GetDateTimeOr, GetNullableDateTime, GetTrimmedStringOrNull,
// GetNumberAsStringOrNull, GetDoubleCoercedOr, GetDoubleCoercedOrNull, GetBoolCoercedOrNull, AsStringOrNull,
// AsInt64Or, AsBooleanOr, AsNullableUtcDateTime) live once in AnointedAutomation.Optimization.BsonMap (#798);
// the shared numeric/string helpers they and this class use live once in this assembly's internal BsonValueReaders.
// This class keeps only the Mongo-specific readers and calls those shared helpers.
// Deliberate fixes versus the legacy copies (documented per member):
//   * BsonNull is never rendered as the text "BsonNull".
//   * Narrowing (Int64 -> int, double -> long/int) is range-checked: overflow yields the fallback/null, never a wrapped value.
//   * Integral values are never routed through double (no precision loss above 2^53).
//   * String number parsing is culture-invariant.
// Lives in its own namespace (AnointedAutomation.Repository.Mongo.Bson) so importing the root namespace does not bring
// these extension names into scope next to a consumer's own helpers.

using System;
using System.Globalization;
using MongoDB.Bson;

namespace AnointedAutomation.Repository.Mongo.Bson
{
    /// <summary>
    /// Null-safe accessors for <see cref="BsonDocument"/> / <see cref="BsonValue"/>. The members whose name ends in
    /// <c>Or</c> take the caller's fallback by contract: a miss returns exactly that argument.
    /// </summary>
    public static class BsonValueExtensions
    {
        /// <summary>
        /// A long id from a BSON scalar: Int64, Int32, Double (truncated, range-checked), or a string whose text after the
        /// last '/' (whole string when none, so "gid://shopify/X/5" and "5" both work) parses with
        /// <see cref="NumberStyles.Integer"/> invariant. Null for C# null, BsonNull and anything else.
        /// </summary>
        public static long? AsInt64OrGidTailOrNull(this BsonValue? value)
        {
            if (value == null || value.IsBsonNull)
            {
                return null;
            }

            long? n = BsonValueReaders.AsInt64TruncOrNull(value, includeDecimal128: false);
            if (n.HasValue)
            {
                return n;
            }

            return value.IsString ? ParseGidTail(value.AsString) : null;
        }

        /// <summary>Long from Int64, Int32 or Double (truncated, range-checked); <paramref name="fallback"/> otherwise (strings too).</summary>
        public static long AsInt64TruncOr(this BsonValue? value, long fallback = 0)
        {
            long? parsed = BsonValueReaders.AsInt64TruncOrNull(value, includeDecimal128: false);
            return parsed != null ? parsed.Value : fallback;
        }

        /// <summary>
        /// Like <see cref="AsInt64OrGidTailOrNull"/> but integral-only: Int64, Int32 or a gid-tail string; a Double gives null.
        /// </summary>
        public static long? AsIntegralOrGidTailInt64OrNull(this BsonValue? value)
        {
            if (value == null || value.IsBsonNull)
            {
                return null;
            }

            if (value.IsString)
            {
                return ParseGidTail(value.AsString);
            }

            if (value.IsInt64)
            {
                return value.AsInt64;
            }

            return value.IsInt32 ? value.AsInt32 : (long?)null;
        }

        /// <summary>
        /// Int64 or Int32 exactly, or a string parsed with <see cref="NumberStyles.Integer"/> invariant; <paramref name="fallback"/>
        /// for everything else INCLUDING Double (a legacy id stored as long-or-string).
        /// </summary>
        public static long AsIntegralOrNumericStringInt64Or(this BsonValue? value, long fallback = 0)
        {
            if (value == null)
            {
                return fallback;
            }

            if (value.IsInt64)
            {
                return value.AsInt64;
            }

            if (value.IsInt32)
            {
                return value.AsInt32;
            }

            return value.IsString && long.TryParse(value.AsString, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed)
                ? parsed
                : fallback;
        }

        /// <summary>
        /// Int from Int32, Int64 (range-checked) or Double (truncated, range-checked); null otherwise. (Legacy copies
        /// wrapped on overflow; fixed.)
        /// </summary>
        public static int? AsNullableInt32Trunc(this BsonValue? value) =>
            BsonValueReaders.AsInt32TruncOrNull(value, includeDecimal128: false);

        /// <summary>
        /// A quantity: Int32; Int64 within int range; a Double within 0.0001 of an integer (rounded, range-checked); a string
        /// parsed with <see cref="NumberStyles.Integer"/> invariant into int. Null otherwise (1.5, overflow, BsonNull).
        /// </summary>
        public static int? AsQuantityInt32OrNull(this BsonValue? value)
        {
            if (value == null || value.IsBsonNull)
            {
                return null;
            }

            if (value.IsInt32)
            {
                return value.AsInt32;
            }

            if (value.IsInt64)
            {
                long v = value.AsInt64;
                return v >= int.MinValue && v <= int.MaxValue ? (int)v : (int?)null;
            }

            if (value.IsDouble)
            {
                double d = value.AsDouble;
                return RoundQuantity(d);
            }

            return value.IsString && int.TryParse(value.AsString, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
                ? parsed
                : (int?)null;
        }

        /// <summary>A string's value; anything else (including C# null) gives null.</summary>
        public static string? AsStringStrictOrNull(this BsonValue? value) =>
            value != null && value.IsString ? value.AsString : null;

        /// <summary>
        /// Like <c>GetDoubleCoercedOrNull</c> (Float, invariant) but a NUMERIC value that is NaN or +/-Infinity gives
        /// null (commission math must never propagate them). Note: a STRING "NaN"/"Infinity" still parses, as before.
        /// </summary>
        public static double? GetFiniteDoubleCoercedOrNull(this BsonDocument? doc, string name)
        {
            BsonValue? value = doc.GetValueOrNull(name);
            if (value == null)
            {
                return null;
            }

            if (value.IsNumeric)
            {
                double n = value.ToDouble();
                return double.IsNaN(n) || double.IsInfinity(n) ? (double?)null : n;
            }

            return value.IsString
                && double.TryParse(value.AsString, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed)
                ? parsed
                : (double?)null;
        }

        /// <summary>
        /// The value of <paramref name="primaryName"/> when the key EXISTS (even BsonNull), else of
        /// <paramref name="fallbackName"/> when it exists, else null. (Pascal/camel key fallback.)
        /// </summary>
        public static BsonValue? GetFirstPresent(this BsonDocument? doc, string primaryName, string fallbackName)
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

        /// <summary>
        /// The first of the dotted <paramref name="paths"/> holding a usable number: a numeric value (Double/Decimal128
        /// truncated, range-checked) or a string parsed with <see cref="NumberStyles.Integer"/> invariant. A BsonNull, an
        /// unparseable string or an out-of-range number falls through to the next path. 0 when none.
        /// </summary>
        public static long GetInt64FromPathsOr(this BsonDocument? doc, long fallback, params string[]? paths)
        {
            if (paths == null)
            {
                return fallback;
            }

            foreach (string path in paths)
            {
                BsonValue? v = doc.GetPath(path);
                if (v == null || v.IsBsonNull)
                {
                    continue;
                }

                long? n = BsonValueReaders.AsInt64TruncOrNull(v, includeDecimal128: true);
                if (n.HasValue)
                {
                    return n.Value;
                }

                if (v.IsString && long.TryParse(v.AsString, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed))
                {
                    return parsed;
                }
            }

            return fallback;
        }

        /// <summary>Int64, Int32 or Double (truncated, range-checked) as long; strings/Decimal128/other give the fallback.</summary>
        public static long GetInt64TruncOr(this BsonDocument? doc, string name, long fallback = 0)
        {
            long? value = BsonValueReaders.AsInt64TruncOrNull(doc.GetValueOrNull(name), includeDecimal128: false);
            return value != null ? value.Value : fallback;
        }

        /// <summary>Int32, or Int64 within int range, ONLY; anything else (including Int64 overflow) gives the fallback.</summary>
        public static int GetIntegralInt32Or(this BsonDocument? doc, string name, int fallback = 0)
        {
            BsonValue? v = doc.GetValueOrNull(name);
            if (v == null)
            {
                return fallback;
            }

            if (v.IsInt32)
            {
                return v.AsInt32;
            }

            if (v.IsInt64 && v.AsInt64 >= int.MinValue && v.AsInt64 <= int.MaxValue)
            {
                return (int)v.AsInt64;
            }

            return fallback;
        }

        // ================================================================== numbers (Mongo-specific)

        /// <summary>Int32 or Int64 ONLY (Double, Decimal128, strings give the fallback) as long.</summary>
        public static long GetIntegralInt64Or(this BsonDocument? doc, string name, long fallback = 0)
        {
            BsonValue? v = doc.GetValueOrNull(name);
            if (v == null)
            {
                return fallback;
            }

            if (v.IsInt64)
            {
                return v.AsInt64;
            }

            return v.IsInt32 ? v.AsInt32 : fallback;
        }

        // ================================================================== strings (Mongo-specific)

        /// <summary><c>GetStringOrNull</c> with "" collapsed to null. Whitespace kept, no trim.</summary>
        public static string? GetNonEmptyStringOrNull(this BsonDocument? doc, string name)
        {
            string? s = BsonValueReaders.GetStringOrNull(doc, name);
            return string.IsNullOrEmpty(s) ? null : s;
        }

        /// <summary>
        /// Dotted-path lookup ("a.b.c"): a name without '.' is a direct lookup; otherwise each segment must be an
        /// embedded document. Any miss gives null. A BsonNull leaf is returned as BsonNull. Null doc gives null.
        /// </summary>
        public static BsonValue? GetPath(this BsonDocument? doc, string? path)
        {
            if (doc == null || path == null)
            {
                return null;
            }

            if (path.IndexOf('.') < 0)
            {
                return doc.TryGetValue(path, out BsonValue direct) ? direct : null;
            }

            BsonValue current = doc;
            foreach (string part in path.Split('.'))
            {
                if (current is BsonDocument d && d.TryGetValue(part, out BsonValue next))
                {
                    current = next;
                }
                else
                {
                    return null;
                }
            }

            return current;
        }

        /// <summary>
        /// The first of the dotted <paramref name="paths"/> (see <see cref="GetPath"/>) whose value is present and not
        /// BsonNull: a string's value, otherwise the value's <see cref="object.ToString()"/> (as <c>BsonValue</c> overrides it). "" when none.
        /// </summary>
        public static string GetStringFromPathsOrEmpty(this BsonDocument? doc, params string[]? paths)
        {
            if (paths == null)
            {
                return string.Empty;
            }

            foreach (string path in paths)
            {
                BsonValue? v = doc.GetPath(path);
                if (v == null || v.IsBsonNull)
                {
                    continue;
                }

                string? text = v.IsString ? v.AsString : v.ToString();
                if (text != null)
                {
                    return text;
                }

                // The OrEmpty suffix is the contract: no text from the first present path is "", stated by the caller's
                // choice of this member.
                return string.Empty;
            }

            return string.Empty;
        }
        // ================================================================== presence / navigation

        /// <summary>The element when present and not BsonNull; otherwise null. Null doc gives null.</summary>
        public static BsonValue? GetValueOrNull(this BsonDocument? doc, string name) =>
            BsonValueReaders.Has(doc, name) ? doc[name] : null;

        /// <summary>The first of <paramref name="keys"/> present and not BsonNull; null when none.</summary>
        public static BsonValue? PickFirstNonNull(this BsonDocument? doc, params string[]? keys)
        {
            if (doc == null || keys == null)
            {
                return null;
            }

            foreach (string k in keys)
            {
                if (doc.TryGetValue(k, out BsonValue v) && v != null && !v.IsBsonNull)
                {
                    return v;
                }
            }

            return null;
        }

        // ================================================================== helpers (Mongo-specific)

        private static long? ParseGidTail(string? s)
        {
            if (s == null)
            {
                return null;
            }

            int slash = s.LastIndexOf('/');
            string tail = slash >= 0 ? s.Substring(slash + 1) : s;
            return long.TryParse(tail, NumberStyles.Integer, CultureInfo.InvariantCulture, out long id) ? id : (long?)null;
        }

        private static int? RoundQuantity(double d)
        {
            if (double.IsNaN(d) || double.IsInfinity(d))
            {
                return null;
            }

            double r = Math.Round(d);
            return Math.Abs(d - r) < 0.0001 && r >= int.MinValue && r <= int.MaxValue ? (int)r : (int?)null;
        }
    }
}
