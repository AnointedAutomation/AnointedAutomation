// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using System.Text.Json.Nodes;
using AnointedAutomation.ETL;
using AnointedAutomation.Logging;
using AnointedAutomation.Utility.TypeMapping;
using static AnointedAutomation.Utility.TypeMapping.TypeMapUtilities;

namespace AnointedAutomation.Adapter.SQLite
{
    /// <summary>Explicit SQLite type affinity to ETL field type mapping and conversion rules.</summary>
    /// <remarks>
    /// SQLite stores values with column affinity (TEXT, INTEGER, REAL, BLOB, NUMERIC) but the actual storage
    /// class of a cell can differ. This mapper declares the conversion rules so no value is silently coerced or
    /// given a fallback default. REAL/NUMERIC are binary floating point; they map to Decimal with the fixed
    /// scale below. Callers requiring exact decimal storage should store values as TEXT and map them explicitly.
    /// </remarks>
    public static class SQLiteTypeMap
    {
        /// <summary>Fixed decimal scale used for REAL and NUMERIC affinities.</summary>
        public const int RealScale = 4;

        /// <summary>Prefix used in error messages for field type column names.</summary>
        private static readonly string ColumnPrefix = "AnointedAutomation.Adapter.SQLite";

        /// <summary>Date time format string for formatting UTC timestamps.</summary>
        private static readonly string DateTimeFormat = "yyyy-MM-ddTHH:mm:ss.fffffffZ";

        /// <summary>Returns true when a declared type names a Boolean affinity.</summary>
        public static bool ContainsBool(string type)
        {
            return type.Contains("BOOL") || type.Contains("BOOLEAN");
        }

        /// <summary>Returns true when a declared type names a BLOB affinity.</summary>
        public static bool IsBlobAffinity(string type)
        {
            return type.Contains("BLOB");
        }

        /// <summary>Returns true when a declared type names a date/time affinity.</summary>
        public static bool IsDateTimeAffinity(string type)
        {
            return type.Contains("DATE") || type.Contains("TIME") || type.Contains("DATETIME");
        }

        /// <summary>Returns true when a declared type names an INTEGER affinity.</summary>
        public static bool IsIntegerAffinity(string type)
        {
            return type.Contains("INT")
                && !type.Contains("CHAR")
                && !type.Contains("CLOB")
                && !type.Contains("TEXT");
        }

        /// <summary>Returns true when a declared type names a REAL affinity.</summary>
        public static bool IsRealAffinity(string type)
        {
            return type.Contains("REAL")
                || type.Contains("FLOA")
                || type.Contains("DOUB");
        }

        /// <summary>Returns true when a declared type names a TEXT affinity.</summary>
        public static bool IsTextAffinity(string type)
        {
            return type.Contains("CHAR")
                || type.Contains("CLOB")
                || type.Contains("TEXT")
                || type.Contains("VARCHAR");
        }

        /// <summary>Validates a SQLite identifier (table or column name) so only bounded identifiers are interpolated into SQL.</summary>
        public static bool IsValidIdentifier(string name)
        {
            if (name.Length == 0)
            {
                return false;
            }

            char first = name[0];
            if (!(char.IsLetter(first) || first == '_'))
            {
                return false;
            }

            for (int i = 1; i < name.Length; i++)
            {
                char c = name[i];
                if (!(char.IsLetterOrDigit(c) || c == '_'))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Parses a JSON document into a <see cref="JsonNode"/>, failing fast when the text is not valid JSON.</summary>
        public static JsonNode ParseJson(string text, string columnName) => TypeMapUtilities.ParseJson(text, columnName)!;

        /// <summary>Quotes an already-validated identifier for use in SQL text.</summary>
        public static string QuoteIdentifier(string name) => "\"" + name.Replace("\"", "\"\"") + "\"";

        /// <summary>Converts a raw cell value to a Boolean.</summary>
        public static bool ToBoolean(object? value, string columnName) => TypeMapUtilities.ToBoolean(value, columnName);

        /// <summary>Converts a JSON value to a Boolean.</summary>
        public static bool ToBoolean(JsonNode? value, string columnName) => TypeMapUtilities.ToBoolean(value, columnName);

        /// <summary>Converts a raw cell value to a Base64-encoded byte array.</summary>
        public static byte[] ToByteArray(object? value, string columnName)
        {
            if (value is string s)
            {
                try
                {
                    return Convert.FromBase64String(s);
                }
                catch (FormatException exception)
                {
                    LogMessage.Warning("SQLiteTypeMap.ToByteArray: the value is not valid base64.", exception, ("column", columnName));
                    throw new InvalidOperationException(ColumnPrefix + columnName + "' is not valid base64 binary: '" + s + "'.", exception);
                }
            }

            throw new InvalidOperationException(ColumnPrefix + columnName + "' is not binary: '" + value!.ToString() + "'.");
        }

        /// <summary>Converts a raw cell value to a decimal.</summary>
        public static decimal ToDecimal(object? value, string columnName) => TypeMapUtilities.ToDecimal(value, columnName);

        /// <summary>Converts a JSON value to a decimal.</summary>
        public static decimal ToDecimal(JsonNode? value, string columnName) => TypeMapUtilities.ToDecimal(value, columnName);

        /// <summary>Maps a SQLite declared type to an ETL <see cref="FieldType"/> using SQLite affinity rules.</summary>
        /// <param name="declaredType">The declared type from PRAGMA table_info, or null when untyped.</param>
        /// <returns>The mapped field type.</returns>
        public static FieldType ToFieldType(string? declaredType)
        {
            string type = declaredType == null ? string.Empty : declaredType.Trim().ToUpperInvariant();
            if (type.Length == 0)
            {
                return FieldType.String;
            }

            if (ContainsBool(type))
            {
                return FieldType.Boolean;
            }

            if (IsIntegerAffinity(type))
            {
                return FieldType.Integer;
            }

            if (IsRealAffinity(type))
            {
                return FieldType.Decimal;
            }

            if (IsBlobAffinity(type))
            {
                return FieldType.Binary;
            }

            if (IsTextAffinity(type))
            {
                return FieldType.String;
            }

            if (IsDateTimeAffinity(type))
            {
                return FieldType.DateTimeUtc;
            }

            // NUMERIC (the default affinity) may hold integers or decimals; map to decimal to preserve fractions.
            return FieldType.Decimal;
        }

        /// <summary>Converts a source cell value to a <see cref="JsonNode"/> using the column's declared field type.</summary>
        /// <param name="value">The raw reader value.</param>
        /// <param name="type">The declared field type.</param>
        /// <param name="columnName">The column name, used in error messages.</param>
        /// <returns>A JSON node, or null when the value is DBNull.</returns>
        public static JsonNode? ToJsonNode(object? value, FieldType type, string columnName)
        {
            if (value == null || value == DBNull.Value)
            {
                return null;
            }

            return ConvertNode(value, type, columnName);
        }

        /// <summary>Converts a raw cell value to a 64-bit integer.</summary>
        public static long ToLong(object? value, string columnName)
        {
            if (value is long l) { return l; }
            if (value is int i) { return i; }
            if (value is string s && long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed))
            {
                return parsed;
            }

            throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a valid integer: '" + value!.ToString() + "'.");
        }

        /// <summary>Converts a JSON value to a 64-bit integer.</summary>
        public static long ToLong(JsonNode? value, string columnName) => TypeMapUtilities.ToLong(value, columnName);

        /// <summary>Converts a mapped JSON value to a parameter value for SQLite, using the target field type.</summary>
        /// <param name="value">The mapped JSON value.</param>
        /// <param name="type">The target field type.</param>
        /// <param name="columnName">The column name, used in error messages.</param>
        /// <returns>A value suitable for a SQLite parameter, or DBNull.Value when null.</returns>
        public static object ToParameterValue(JsonNode? value, FieldType type, string columnName)
        {
            if (value == null)
            {
                return DBNull.Value;
            }

            return ConvertParameter(value, type, columnName);
        }

        /// <summary>Converts a cell value to a UTC ISO-8601 timestamp string.</summary>
        public static string ToUtcString(object? value, string columnName)
        {
            if (value is DateTimeOffset dto)
            {
                return dto.UtcDateTime.ToString(DateTimeFormat, CultureInfo.InvariantCulture);
            }

            if (value is DateTime dt)
            {
                DateTime utc = dt.Kind == DateTimeKind.Utc ? dt : DateTime.SpecifyKind(dt, DateTimeKind.Utc);
                return utc.ToString(DateTimeFormat, CultureInfo.InvariantCulture);
            }

            if (value is long unix)
            {
                return DateTimeOffset.FromUnixTimeSeconds(unix).UtcDateTime.ToString(DateTimeFormat, CultureInfo.InvariantCulture);
            }

            if (value is double julian)
            {
                DateTimeOffset fromJulian = new DateTimeOffset(4714, 11, 24, 12, 0, 0, TimeSpan.Zero).AddDays(julian);
                return fromJulian.UtcDateTime.ToString(DateTimeFormat, CultureInfo.InvariantCulture);
            }

            if (value is string text)
            {
                if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset parsed))
                {
                    return parsed.UtcDateTime.ToString(DateTimeFormat, CultureInfo.InvariantCulture);
                }

                throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a valid UTC timestamp: '" + text + "'.");
            }

            throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a valid UTC timestamp: '" + value!.ToString() + "'.");
        }

        private static JsonNode? ConvertNode(object? value, FieldType type, string columnName)
        {
            switch (type)
            {
                case FieldType.String:
                    return ConvertToString(value);
                case FieldType.Integer:
                    return ToLong(value, columnName);
                case FieldType.Decimal:
                    return ToDecimal(value, columnName);
                case FieldType.Boolean:
                    return ToBoolean(value, columnName);
                case FieldType.DateTimeUtc:
                    return ToUtcString(value, columnName);
                case FieldType.Binary:
                    return ConvertToBinary(value, columnName);
                case FieldType.Json:
                {
                    string? text = Convert.ToString(value, CultureInfo.InvariantCulture);
                    if (text == null)
                    {
                        return ParseJson(string.Empty, columnName);
                    }

                    return ParseJson(text, columnName);
                }
                default:
                    throw new InvalidOperationException(ColumnPrefix + columnName + "' is an unsupported field type '" + type + "'.");
            }
        }

        private static object ConvertParameter(JsonNode? value, FieldType type, string columnName)
        {
            switch (type)
            {
                case FieldType.String:
                    return GetString(value, columnName)!;
                case FieldType.Integer:
                    return ToLong(value, columnName);
                case FieldType.Decimal:
                    return ToDecimal(value, columnName);
                case FieldType.Boolean:
                    return ToBoolean(value, columnName) ? 1L : 0L;
                case FieldType.DateTimeUtc:
                    return GetString(value, columnName)!;
                case FieldType.Binary:
                    return Convert.FromBase64String(GetString(value, columnName)!);
                case FieldType.Json:
                    return value!.ToJsonString();
                default:
                    throw new InvalidOperationException(ColumnPrefix + columnName + "' is an unsupported field type '" + type + "'.");
            }
        }

        private static JsonNode? ConvertToBinary(object? value, string columnName)
        {
            byte[] bytes;
            if (value is byte[] byteArray)
            {
                bytes = byteArray;
            }
            else
            {
                bytes = ToByteArray(value, columnName);
            }

            return Convert.ToBase64String(bytes);
        }

        private static JsonNode? ConvertToString(object? value)
        {
            return Convert.ToString(value, CultureInfo.InvariantCulture)!;
        }

    }
}
