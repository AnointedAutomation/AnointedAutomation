// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using AnointedAutomation.Logging;
using System.Text.Json.Nodes;

namespace AnointedAutomation.Utility.TypeMapping
{
    /// <summary>Utility methods for type mapping and conversion operations.</summary>
    public static class TypeMapUtilities
    {
        private const int _commandTimeoutSeconds = 30;

        /// <summary>Command timeout in seconds for SQLite operations.</summary>
        public static int CommandTimeoutSeconds
        {
            get { return _commandTimeoutSeconds; }
        }

        /// <summary>Converts a value to a string, handling null safely.</summary>
        public static string? GetString(object? value, string columnName)
        {
            if (value == null)
            {
                return null;
            }

            if (value is string s)
            {
                return s;
            }

            return value.ToString();
        }

        /// <summary>Converts a raw cell value to a <see cref="JsonNode"/>, failing fast when the text is not valid JSON.</summary>
        public static JsonNode? ParseJson(string text, string columnName)
        {
            try
            {
                return JsonNode.Parse(text);
            }
            catch (FormatException exception)
            {
                LogMessage.Warning("TypeMapUtilities.ParseJson: invalid JSON for column '" + columnName + "'.", exception);
                return null;
            }
        }

        /// <summary>Converts a raw cell value to a Boolean.</summary>
        public static bool ToBoolean(object? value, string columnName)
        {
            if (value == null)
            {
                return false;
            }

            if (value is bool b)
            {
                return b;
            }

            if (value is string s)
            {
                return string.Equals(s, "true", StringComparison.OrdinalIgnoreCase);
            }

            return Convert.ToBoolean(value);
        }

        /// <summary>Converts a JSON value to a Boolean.</summary>
        public static bool ToBoolean(JsonNode? value, string columnName)
        {
            if (value == null)
            {
                return false;
            }

            if (value is JsonValue jv && jv.TryGetValue(out bool? boolValue))
            {
                return boolValue.Value;
            }

            return false;
        }

        /// <summary>Converts a raw cell value to a decimal.</summary>
        public static decimal ToDecimal(object? value, string columnName)
        {
            if (value == null)
            {
                return 0m;
            }

            if (value is decimal d)
            {
                return d;
            }

            if (value is double dbl)
            {
                return (decimal)dbl;
            }

            if (value is int i)
            {
                return i;
            }

            if (value is long l)
            {
                return l;
            }

            if (value is string s)
            {
                return decimal.Parse(s, CultureInfo.InvariantCulture);
            }

            return Convert.ToDecimal(value);
        }

        /// <summary>Converts a JSON value to a decimal.</summary>
        public static decimal ToDecimal(JsonNode? value, string columnName)
        {
            if (value == null)
            {
                return 0m;
            }

            if (value is JsonValue jv && jv.TryGetValue(out decimal? decimalValue))
            {
                return decimalValue.Value;
            }

            return 0m;
        }

        /// <summary>Converts a raw cell value to a 64-bit integer.</summary>
        public static long ToLong(object? value, string columnName)
        {
            if (value == null)
            {
                return 0L;
            }

            if (value is long l)
            {
                return l;
            }

            if (value is int i)
            {
                return i;
            }

            if (value is double d)
            {
                return (long)d;
            }

            if (value is decimal dec)
            {
                return (long)dec;
            }

            if (value is string s && long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed))
            {
                return parsed;
            }

            return 0L;
        }

        /// <summary>Converts a JSON value to a 64-bit integer.</summary>
        public static long ToLong(JsonNode? value, string columnName)
        {
            if (value == null)
            {
                return 0L;
            }

            if (value is JsonValue jv)
            {
                if (jv.TryGetValue(out long? longValue))
                {
                    return longValue.Value;
                }

                if (jv.TryGetValue(out int? intValue))
                {
                    return intValue.Value;
                }

                if (jv.TryGetValue(out double? doubleValue))
                {
                    return (long)doubleValue.Value;
                }

                if (jv.TryGetValue(out decimal? decimalValue))
                {
                    return (long)decimalValue.Value;
                }

                if (jv.TryGetValue(out string? stringValue) && long.TryParse(stringValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed))
                {
                    return parsed;
                }
            }

            return 0L;
        }
    }
}