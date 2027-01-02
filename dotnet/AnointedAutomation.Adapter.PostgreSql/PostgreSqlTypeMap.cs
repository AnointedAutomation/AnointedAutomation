// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using AnointedAutomation.ETL;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Adapter.PostgreSql
{
    /// <summary>Explicit PostgreSQL type mapping and conversion rules for the ETL adapter contract.</summary>
    /// <remarks>
    /// Supported scalar types are mapped without implicit lossy coercion. Binary floating point,
    /// zone-less date/time values without a UTC convention, arrays and other PostgreSQL extension
    /// types fail closed. Numeric precision and scale beyond the decimal range fail closed.
    /// </remarks>
    public static class PostgreSqlTypeMap
    {
        private const string ColumnKey = "column";

        private const string ColumnPrefix = "Column '";

        /// <summary>Default command timeout in seconds.</summary>
        public const int CommandTimeoutSeconds = 30;

        /// <summary>ISO-8601 UTC timestamp format used for DateTimeUtc values.</summary>
        public const string DateTimeFormat = "yyyy-MM-ddTHH:mm:ss.fffffffZ";

        private const string KeyColumnPrefix = "The key column '";

        /// <summary>Largest decimal precision and scale supported by the ETL field type.</summary>
        public const int MaxDecimalPrecision = 28;

        /// <summary>Largest PostgreSQL identifier length in bytes for validated ASCII identifiers.</summary>
        public const int MaxIdentifierLength = 63;

        private static readonly Dictionary<string, FieldType> SimpleTypeMappings = new Dictionary<string, FieldType>(StringComparer.Ordinal)
        {
            { "smallint", FieldType.Integer },
            { "integer", FieldType.Integer },
            { "bigint", FieldType.Integer },
            { "boolean", FieldType.Boolean },
            { "text", FieldType.String },
            { "character varying", FieldType.String },
            { "character", FieldType.String },
            { "uuid", FieldType.String },
            { "bytea", FieldType.Binary },
            { "timestamp with time zone", FieldType.DateTimeUtc },
            { "timestamp without time zone", FieldType.DateTimeUtc },
            { "timestamp", FieldType.DateTimeUtc },
            { "timestamptz", FieldType.DateTimeUtc },
            { "json", FieldType.Json },
            { "jsonb", FieldType.Json },
        };

        /// <summary>Formats a raw key value as a stable string identity.</summary>
        /// <param name="value">The raw database key value.</param>
        /// <param name="columnName">The key column name, used in error messages.</param>
        /// <returns>The stable key string.</returns>
        public static string FormatKeyValue(object? value, string columnName)
        {
            if (value == null || value == DBNull.Value)
            {
                throw new InvalidOperationException(KeyColumnPrefix + columnName + "' contains null.");
            }

            string? simple = TryFormatSimpleKeyValue(value, columnName);
            if (simple != null)
            {
                return simple;
            }

            if (value is string text)
            {
                if (text.Length == 0)
                {
                    throw new InvalidOperationException(KeyColumnPrefix + columnName + "' contains an empty string.");
                }

                return text;
            }

            if (value is bool)
            {
                throw new InvalidOperationException(KeyColumnPrefix + columnName + "' has an unsupported key type Boolean.");
            }

            if (value is IFormattable formattable)
            {
                string formatted = formattable.ToString(null, CultureInfo.InvariantCulture);
                if (string.IsNullOrEmpty(formatted))
                {
                    throw new InvalidOperationException(KeyColumnPrefix + columnName + "' produced an empty key value.");
                }

                return formatted;
            }

            throw new InvalidOperationException(KeyColumnPrefix + columnName + "' has an unsupported key value type '" + value.GetType().Name + "'.");
        }

        /// <summary>Converts a target key string back to the typed parameter value for a column.</summary>
        /// <param name="targetKey">The key string.</param>
        /// <param name="type">The declared field type.</param>
        /// <param name="columnName">The column name, used in error messages.</param>
        /// <param name="nativeType">The PostgreSQL native type name when known.</param>
        /// <returns>The typed parameter value.</returns>
        public static object FromKeyString(string targetKey, FieldType type, string columnName, string? nativeType = null)
        {
            if (targetKey == null)
            {
                throw new ArgumentNullException(nameof(targetKey));
            }

            switch (type)
            {
                case FieldType.String:
                    return ParseStringKey(targetKey, columnName, nativeType);
                case FieldType.Integer:
                    return ParseIntegerKey(targetKey, columnName);
                case FieldType.Decimal:
                    return ParseDecimalKey(targetKey, columnName);
                case FieldType.DateTimeUtc:
                    return ParseDateTimeKey(targetKey, columnName);
                case FieldType.Binary:
                    return ParseBinaryKey(targetKey, columnName);

                case FieldType.Boolean:
                case FieldType.Json:
                default:
                    throw new InvalidOperationException(ColumnPrefix + columnName + "' has unsupported key field type '" + type + "'.");
            }
        }

        /// <summary>Validates a PostgreSQL identifier so only bounded identifiers are interpolated into SQL.</summary>
        /// <param name="name">The table, schema or column identifier.</param>
        /// <returns>True when the identifier is safe and within the PostgreSQL limit.</returns>
        public static bool IsValidIdentifier(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length > MaxIdentifierLength)
            {
                return false;
            }

            char first = name[0];
            if (!(IsAsciiLetter(first) || first == '_'))
            {
                return false;
            }

            for (int i = 1; i < name.Length; i++)
            {
                char c = name[i];
                if (!(IsAsciiLetter(c) || (c >= '0' && c <= '9') || c == '_'))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Quotes a validated PostgreSQL identifier for SQL text.</summary>
        /// <param name="name">The identifier.</param>
        /// <returns>The quoted identifier.</returns>
        public static string QuoteIdentifier(string name)
        {
            if (!IsValidIdentifier(name))
            {
                throw new ArgumentException("The identifier '" + name + "' is not a valid PostgreSQL identifier.", nameof(name));
            }

            return "\"" + name + "\"";
        }

        /// <summary>Quotes a validated schema and table name for SQL text.</summary>
        /// <param name="schemaName">The schema name.</param>
        /// <param name="tableName">The table name.</param>
        /// <returns>The quoted qualified name.</returns>
        public static string QuoteQualifiedIdentifier(string schemaName, string tableName)
        {
            return QuoteIdentifier(schemaName) + "." + QuoteIdentifier(tableName);
        }

        /// <summary>Maps PostgreSQL metadata types to an ETL <see cref="FieldType"/>.</summary>
        /// <param name="dataType">The information_schema data_type value.</param>
        /// <param name="udtName">The PostgreSQL udt_name value.</param>
        /// <param name="numericPrecision">The declared numeric precision when present.</param>
        /// <param name="numericScale">The declared numeric scale when present.</param>
        /// <returns>The mapped field type.</returns>
        public static FieldType ToFieldType(string dataType, string udtName, int? numericPrecision, int? numericScale)
        {
            if (string.IsNullOrWhiteSpace(dataType))
            {
                throw new InvalidOperationException("PostgreSQL column metadata has no data type.");
            }

            if (string.IsNullOrWhiteSpace(udtName))
            {
                throw new InvalidOperationException("PostgreSQL column metadata has no native type name.");
            }

            if (SimpleTypeMappings.TryGetValue(dataType, out FieldType simpleType))
            {
                return simpleType;
            }

            if (string.Equals(dataType, "numeric", StringComparison.Ordinal) || string.Equals(dataType, "decimal", StringComparison.Ordinal))
            {
                if (!numericPrecision.HasValue || !numericScale.HasValue)
                {
                    throw new InvalidOperationException("PostgreSQL numeric column '" + udtName + "' has no declared precision and scale.");
                }

                ValidatePrecisionAndScale(numericPrecision.Value, numericScale.Value);
                return FieldType.Decimal;
            }

            throw new NotSupportedException("PostgreSQL type '" + dataType + "' (native '" + udtName + "') is not supported by the ETL adapter contract.");
        }

        /// <summary>Converts a raw PostgreSQL cell value to a typed <see cref="JsonNode"/>.</summary>
        /// <param name="value">The reader value.</param>
        /// <param name="type">The declared field type.</param>
        /// <param name="columnName">The column name, used in error messages.</param>
        /// <returns>The typed JSON value, or null for SQL NULL.</returns>
        public static JsonNode? ToJsonNode(object? value, FieldType type, string columnName)
        {
            if (value == null || value == DBNull.Value)
            {
                return null;
            }

            switch (type)
            {
                case FieldType.String:
                    return CreateStringJson(value, columnName);
                case FieldType.Integer:
                case FieldType.Decimal:
                case FieldType.Boolean:
                case FieldType.DateTimeUtc:
                case FieldType.Binary:
                    return CreatePrimitiveJson(value, type, columnName);
                case FieldType.Json:
                    return ToJson(value, columnName);
            }

            throw new InvalidOperationException(ColumnPrefix + columnName + "' has unsupported field type '" + type + "'.");
        }

        /// <summary>Converts a mapped JSON value to a parameter value for a PostgreSQL command.</summary>
        /// <param name="value">The mapped JSON value.</param>
        /// <param name="type">The target field type.</param>
        /// <param name="columnName">The column name, used in error messages.</param>
        /// <param name="nativeType">The PostgreSQL native type name when known.</param>
        /// <returns>A parameter value, or DBNull.Value for JSON null.</returns>
        public static object ToParameterValue(JsonNode? value, FieldType type, string columnName, string? nativeType = null)
        {
            if (value == null)
            {
                return DBNull.Value;
            }

            switch (type)
            {
                case FieldType.String:
                    return GetStringParameterValue(value, columnName, nativeType);
                case FieldType.Integer:
                    return GetInt64(value, columnName);
                case FieldType.Decimal:
                    return GetDecimal(value, columnName);
                case FieldType.Boolean:
                    return GetBoolean(value, columnName);
                case FieldType.DateTimeUtc:
                    return GetUtcDateTime(value, columnName);
                case FieldType.Binary:
                    return GetBytes(value, columnName);
                case FieldType.Json:
                    return GetJsonParameterValue(value, columnName);
                default:
                    throw new InvalidOperationException(ColumnPrefix + columnName + "' has unsupported field type '" + type + "'.");
            }
        }


        private static JsonNode CreatePrimitiveJson(object value, FieldType type, string columnName)
        {
            switch (type)
            {
                case FieldType.Integer:
                    return JsonValue.Create(ToInt64(value, columnName));
                case FieldType.Decimal:
                    return JsonValue.Create(ToDecimal(value, columnName));
                case FieldType.Boolean:
                    return JsonValue.Create(ToBoolean(value, columnName));
                case FieldType.DateTimeUtc:
                    return JsonValue.Create(ToUtcString(value, columnName));
                case FieldType.Binary:
                    return JsonValue.Create(Convert.ToBase64String(ToBytes(value, columnName)));
                default:
                    throw new InvalidOperationException(ColumnPrefix + columnName + "' has unsupported field type '" + type + "'.");
            }
        }

        private static JsonNode CreateStringJson(object value, string columnName)
        {
            if (value is Guid guid)
            {
                return JsonValue.Create(guid.ToString("D"));
            }

            if (value is string text)
            {
                return JsonValue.Create(text);
            }

            throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a text value.");
        }
        private static bool GetBoolean(JsonNode value, string columnName)
        {
            if (value is JsonValue jsonValue && jsonValue.TryGetValue<bool>(out bool flag))
            {
                return flag;
            }

            throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a boolean value.");
        }

        private static byte[] GetBytes(JsonNode value, string columnName)
        {
            if (value is JsonValue jsonValue && jsonValue.TryGetValue<string>(out string? text) && text != null)
            {
                try
                {
                    return Convert.FromBase64String(text);
                }
                catch (FormatException exception)
                {
                    LogMessage.Warning("PostgreSqlTypeMap: invalid base64 binary.", exception, (ColumnKey, columnName));
                    throw new InvalidOperationException(ColumnPrefix + columnName + "' is not valid base64 binary.", exception);
                }
            }

            throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a base64 binary value.");
        }

        private static decimal GetDecimal(JsonNode value, string columnName)
        {
            if (value is JsonValue jsonValue && jsonValue.TryGetValue<decimal>(out decimal number))
            {
                return number;
            }

            throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a decimal value.");
        }

        private static long GetInt64(JsonNode value, string columnName)
        {
            if (value is JsonValue jsonValue)
            {
                if (jsonValue.TryGetValue<long>(out long integer))
                {
                    return integer;
                }

                if (jsonValue.TryGetValue<int>(out int small))
                {
                    return small;
                }
            }

            throw new InvalidOperationException(ColumnPrefix + columnName + "' is not an integer value.");
        }

        private static string GetJsonParameterValue(JsonNode value, string columnName)
        {
            if (value is not JsonObject && value is not JsonArray)
            {
                throw new InvalidOperationException(ColumnPrefix + columnName + "' requires a JSON object or array.");
            }

            return value.ToJsonString();
        }

        private static string GetString(JsonNode value, string columnName)
        {
            if (value is JsonValue jsonValue && jsonValue.TryGetValue<string>(out string? text) && text != null)
            {
                return text;
            }

            throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a text value.");
        }

        private static object GetStringParameterValue(JsonNode value, string columnName, string? nativeType)
        {
            if (string.Equals(nativeType, "uuid", StringComparison.Ordinal))
            {
                string uuidText = GetString(value, columnName);
                if (!Guid.TryParse(uuidText, out Guid parsedUuid))
                {
                    throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a valid UUID value.");
                }

                return parsedUuid;
            }

            return GetString(value, columnName);
        }

        private static DateTime GetUtcDateTime(JsonNode value, string columnName)
        {
            if (value is JsonValue jsonValue && jsonValue.TryGetValue<string>(out string? text) && !string.IsNullOrWhiteSpace(text))
            {
                if (!DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset parsed))
                {
                    throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a valid UTC timestamp.");
                }

                if (parsed.Offset != TimeSpan.Zero)
                {
                    throw new InvalidOperationException(ColumnPrefix + columnName + "' timestamp must be UTC.");
                }

                return parsed.UtcDateTime;
            }

            throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a valid UTC timestamp.");
        }

        private static bool IsAsciiLetter(char c)
        {
            return (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
        }

        private static byte[] ParseBinaryKey(string targetKey, string columnName)
        {
            try
            {
                return Convert.FromBase64String(targetKey);
            }
            catch (FormatException exception)
            {
                LogMessage.Warning("PostgreSqlTypeMap.FromKeyString: invalid base64 binary key.", exception, (ColumnKey, columnName));
                throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a valid base64 binary key.", exception);
            }
        }

        private static DateTime ParseDateTimeKey(string targetKey, string columnName)
        {
            if (!DateTimeOffset.TryParse(targetKey, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset parsed))
            {
                throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a valid UTC timestamp key.");
            }

            if (parsed.Offset != TimeSpan.Zero)
            {
                throw new InvalidOperationException(ColumnPrefix + columnName + "' key timestamp must be UTC.");
            }

            return parsed.UtcDateTime;
        }

        private static decimal ParseDecimalKey(string targetKey, string columnName)
        {
            if (decimal.TryParse(targetKey, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal number))
            {
                return number;
            }

            throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a valid decimal key.");
        }

        private static long ParseIntegerKey(string targetKey, string columnName)
        {
            if (long.TryParse(targetKey, NumberStyles.Integer, CultureInfo.InvariantCulture, out long integer))
            {
                return integer;
            }

            throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a valid integer key.");
        }

        private static object ParseStringKey(string targetKey, string columnName, string? nativeType)
        {
            if (string.Equals(nativeType, "uuid", StringComparison.Ordinal))
            {
                if (Guid.TryParse(targetKey, out Guid parsed))
                {
                    return parsed;
                }

                throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a valid UUID key.");
            }

            return targetKey;
        }

        private static bool ToBoolean(object value, string columnName)
        {
            if (value is bool flag)
            {
                return flag;
            }

            throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a valid boolean.");
        }

        private static byte[] ToBytes(object value, string columnName)
        {
            if (value is byte[] bytes)
            {
                return bytes;
            }

            if (value is string text)
            {
                try
                {
                    return Convert.FromBase64String(text);
                }
                catch (FormatException exception)
                {
                    LogMessage.Warning("PostgreSqlTypeMap: invalid base64 binary.", exception, (ColumnKey, columnName));
                    throw new InvalidOperationException(ColumnPrefix + columnName + "' is not valid base64 binary.", exception);
                }
            }

            throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a binary value.");
        }

        private static decimal ToDecimal(object value, string columnName)
        {
            if (value is decimal number)
            {
                return number;
            }

            if (value is byte || value is sbyte || value is short || value is ushort || value is int || value is uint || value is long || value is ulong)
            {
                return Convert.ToDecimal(value, CultureInfo.InvariantCulture);
            }

            throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a valid decimal value.");
        }

        private static long ToInt64(object value, string columnName)
        {
            if (value is long integer)
            {
                return integer;
            }

            if (value is byte || value is sbyte || value is short || value is ushort || value is int || value is uint)
            {
                return Convert.ToInt64(value, CultureInfo.InvariantCulture);
            }

            throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a valid 64-bit integer value.");
        }

        private static JsonNode ToJson(object value, string columnName)
        {
            if (value is JsonNode node)
            {
                return node.DeepClone();
            }

            if (value is JsonDocument document)
            {
                return JsonNode.Parse(document.RootElement.GetRawText()) ?? throw new InvalidOperationException(ColumnPrefix + columnName + "' is not valid JSON.");
            }

            if (value is string text)
            {
                try
                {
                    return JsonNode.Parse(text) ?? throw new InvalidOperationException(ColumnPrefix + columnName + "' is not valid JSON.");
                }
                catch (JsonException exception)
                {
                    LogMessage.Warning("PostgreSqlTypeMap: invalid JSON.", exception, (ColumnKey, columnName));
                    throw new InvalidOperationException(ColumnPrefix + columnName + "' is not valid JSON.", exception);
                }
            }

            throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a JSON value.");
        }

        private static string ToUtcString(object value, string columnName)
        {
            if (value is DateTimeOffset dateTimeOffset)
            {
                return dateTimeOffset.UtcDateTime.ToString(DateTimeFormat, CultureInfo.InvariantCulture);
            }

            if (value is DateTime dateTime)
            {
                DateTime utc = dateTime.Kind switch
                {
                    DateTimeKind.Utc => dateTime,
                    DateTimeKind.Local => dateTime.ToUniversalTime(),
                    _ => DateTime.SpecifyKind(dateTime, DateTimeKind.Utc)
                };
                return utc.ToString(DateTimeFormat, CultureInfo.InvariantCulture);
            }

            throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a valid timestamp value.");
        }

        private static string? TryFormatSimpleKeyValue(object value, string columnName)
        {
            if (value is Guid guid)
            {
                return guid.ToString("D");
            }

            if (value is DateTimeOffset dateTimeOffset)
            {
                return ToUtcString(dateTimeOffset, columnName);
            }

            if (value is DateTime dateTime)
            {
                return ToUtcString(dateTime, columnName);
            }

            if (value is byte[] bytes)
            {
                return Convert.ToBase64String(bytes);
            }

            return null;
        }

        private static void ValidatePrecisionAndScale(int precision, int scale)
        {
            if (precision < 1 || precision > MaxDecimalPrecision)
            {
                throw new InvalidOperationException("PostgreSQL numeric precision " + precision.ToString(CultureInfo.InvariantCulture) + " is outside the supported range 1 to " + MaxDecimalPrecision.ToString(CultureInfo.InvariantCulture) + ".");
            }

            if (scale < 0 || scale > precision || scale > MaxDecimalPrecision)
            {
                throw new InvalidOperationException("PostgreSQL numeric scale " + scale.ToString(CultureInfo.InvariantCulture) + " is outside the supported range 0 to " + precision.ToString(CultureInfo.InvariantCulture) + ".");
            }
        }
    }
}
