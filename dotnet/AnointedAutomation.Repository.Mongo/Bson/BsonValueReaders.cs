// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Shared BSON readers used by both AnointedAutomation.Repository.Mongo.Bson.BsonValueExtensions and
// AnointedAutomation.Optimization.BsonMap. They live once here so neither package carries a copy. The type is
// public so Optimization can use it without an InternalsVisibleTo contract.

using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AnointedAutomation.Logging;
using MongoDB.Bson;

namespace AnointedAutomation.Repository.Mongo.Bson
{
    /// <summary>
    /// Shared null-safe readers behind the public BSON accessors in Repository.Mongo and Optimization.
    /// </summary>
    public static class BsonValueReaders
    {
        /// <summary>
        /// The shared truncating reader narrowed to an int: null when the value is non-numeric, non-finite or outside
        /// the int range (it never wraps).
        /// </summary>
        /// <param name="value">The value to read, or null.</param>
        /// <param name="includeDecimal128">True to accept a Decimal128 (truncated); false to treat it as non-numeric.</param>
        /// <returns>The value truncated toward zero when it fits in an int; otherwise null.</returns>
        public static int? AsInt32TruncOrNull(BsonValue? value, bool includeDecimal128)
        {
            long? n = AsInt64TruncOrNull(value, includeDecimal128);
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
        public static long? AsInt64TruncOrNull(BsonValue? value, bool includeDecimal128)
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

        /// <summary>The element when it is a BSON string (untrimmed, "" kept); otherwise null.</summary>
        public static string? GetStringOrNull(BsonDocument? doc, string name) =>
            doc != null
            && Has(doc, name)
            && doc.TryGetValue(name, out BsonValue value)
            && value.IsString
                ? value.AsString
                : null;

        /// <summary>True when <paramref name="doc"/> is non-null and the element exists and is not BsonNull.</summary>
        public static bool Has([NotNullWhen(true)] BsonDocument? doc, string name) =>
            doc != null
            && doc.TryGetValue(name, out BsonValue value)
            && value != null
            && !value.IsBsonNull;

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
                LogMessage.Warning("BsonValueReaders: a Decimal128 value is outside the decimal range, so it has no integer value.", ex);
                return null;
            }

            decimal t = decimal.Truncate(m);
            return t >= long.MinValue && t <= long.MaxValue ? (long)t : (long?)null;
        }

        private static long? TruncToInt64(double d)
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
    }
}
