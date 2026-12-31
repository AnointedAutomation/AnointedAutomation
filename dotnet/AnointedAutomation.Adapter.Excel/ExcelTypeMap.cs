// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using AnointedAutomation.ETL;
using AnointedAutomation.Utility.TypeMapping;
using ClosedXML.Excel;
using static AnointedAutomation.Utility.TypeMapping.TypeMapUtilities;

namespace AnointedAutomation.Adapter.Excel
{
    /// <summary>Excel cell value to ETL field type mapping and conversion rules.</summary>
    /// <remarks>
    /// ClosedXML reports each cell with an XLDataType and a raw value. This mapper converts those values into
    /// JSON nodes by declared field type, and converts mapped JSON values back into cell values for writing.
    /// Leading zeros are preserved by writing text-formatted cells; no silent coercion or fallback defaults are
    /// used. Formula-injection unsafe values (starting with =, +, -, @, or tab) are prefixed with a tab so Excel
    /// never evaluates them as formulas.
    /// </remarks>
    public static class ExcelTypeMap
    {
        /// <summary>Fixed decimal scale declared for inferred Excel decimal columns (Excel stores numbers as doubles).</summary>
        public const int DecimalScale = 15;

        /// <summary>Prefix used in error messages for field type column names.</summary>
        private static readonly string ColumnPrefix = "AnointedAutomation.Adapter.Excel";

        /// <summary>Date time format string for formatting UTC timestamps.</summary>
        private static readonly string DateTimeFormat = "yyyy-MM-ddTHH:mm:ss.fffffffZ";

        private static readonly char[] FormulaUnsafePrefix = new[] { '=', '+', '-', '@', '\t' };

        /// <summary>Returns a formula-injection-safe representation of a text value.</summary>
        public static string FormulaSafe(string text)
        {
            return "\t" + text;
        }

        /// <summary>Returns true when a text value must be protected against formula injection.</summary>
        public static bool IsFormulaUnsafe(string text)
        {
            return text.Length > 0 && Array.IndexOf(FormulaUnsafePrefix, text[0]) >= 0;
        }

        /// <summary>Validates a worksheet name so only bounded sheet names are used.</summary>
        /// <param name="name">Worksheet name to validate.</param>
        /// <returns>true when the name is non-empty and contains no path-separator or Excel-invalid characters.</returns>
        public static bool IsValidSheetName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            return name.All(c => c != '[' && c != ']' && c != '*' && c != '?' && c != '/' && c != '\\' && c != ':');
        }

        /// <summary>Converts a mapped JSON value to an Excel cell value using the target field type.</summary>
        /// <returns>A value suitable for a ClosedXML cell, or null when the value is null.</returns>
        public static object? ToCellValue(JsonNode? value, FieldType type, string columnName)
        {
            if (value == null)
            {
                return null;
            }

            return ConvertCell(value, type, columnName);
        }

        /// <summary>Maps an Excel cell data type and value to an ETL <see cref="FieldType"/>.</summary>
        public static FieldType ToFieldType(object? value)
        {
            if (value == null)
            {
                return FieldType.String;
            }

            if (value is bool)
            {
                return FieldType.Boolean;
            }

            if (value is DateTime || value is DateTimeOffset)
            {
                return FieldType.DateTimeUtc;
            }

            if (value is byte[])
            {
                return FieldType.Binary;
            }

            if (IsNumeric(value))
            {
                return FieldType.Decimal;
            }

            if (value is string text)
            {
                return ClassifyText(text);
            }

            return FieldType.String;
        }

        /// <summary>Converts a raw Excel cell value to a <see cref="JsonNode"/> using the column's declared field type.</summary>
        public static JsonNode? ToJsonNode(object? value, FieldType type, string columnName)
        {
            if (value == null)
            {
                return null;
            }

            return ConvertNode(value, type, columnName);
        }

        internal static void EnsureWithinRoot(string filePath, string allowedRoot)
        {
            if (string.IsNullOrWhiteSpace(allowedRoot))
            {
                throw new ArgumentException("The allowed root must not be empty.", nameof(allowedRoot));
            }

            string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(allowedRoot));
            string fullPath = Path.GetFullPath(filePath);
            StringComparison comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            string prefix = root + Path.DirectorySeparatorChar;
            if (!fullPath.StartsWith(prefix, comparison) && !string.Equals(fullPath, root, comparison))
            {
                throw new UnauthorizedAccessException("The path '" + filePath + "' is outside the allowed root '" + allowedRoot + "'.");
            }
        }

internal static object? ReadCellObject(IXLCell cell)
{
    if (cell.IsEmpty())
    {
        return null;
    }

    if (!string.IsNullOrEmpty(cell.FormulaA1))
    {
        return cell.FormulaA1;
    }

    return ReadCellValue(cell.Value, cell);
}

        private static FieldType ClassifyText(string text)
        {
            if (text.Length == 0)
            {
                return FieldType.String;
            }

            if (IsIntegerText(text))
            {
                return FieldType.Integer;
            }

            if (IsDecimalText(text))
            {
                return FieldType.Decimal;
            }

            if (IsDateTimeText(text))
            {
                return FieldType.DateTimeUtc;
            }

            if (IsBooleanText(text))
            {
                return FieldType.Boolean;
            }

            return FieldType.String;
        }

        private static object? ConvertCell(JsonNode? value, FieldType type, string columnName)
        {
            if (type == FieldType.Json)
            {
                return value!.ToJsonString();
            }

            object? unwrapped = value is JsonValue jsonValue ? UnwrapValue(jsonValue) : value;
            switch (type)
            {
                case FieldType.String:
                    return GetString(unwrapped, columnName);
                case FieldType.Integer:
                    return ToLong(unwrapped, columnName);
                case FieldType.Decimal:
                    return ToDecimal(unwrapped, columnName);
                case FieldType.Boolean:
                    return ToBoolean(unwrapped, columnName);
                case FieldType.DateTimeUtc:
                    return GetString(unwrapped, columnName);
                case FieldType.Binary:
                    return Convert.FromBase64String(GetString(unwrapped, columnName)!);
                default:
                    throw new InvalidOperationException(ColumnPrefix + columnName + "' is an unsupported field type '" + type + "'.");
            }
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
                        throw new InvalidOperationException(ColumnPrefix + columnName + "' is not valid JSON: '<null>'.");
                    }

                    return ParseJson(text, columnName);
                }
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
                string? text = Convert.ToString(value, CultureInfo.InvariantCulture);
                if (text == null)
                {
                    throw new InvalidOperationException(ColumnPrefix + columnName + "' is not binary: '<null>'.");
                }

                bytes = Convert.FromBase64String(text);
            }

            return Convert.ToBase64String(bytes);
        }

        private static string ConvertToString(object? value)
        {
            string? text = Convert.ToString(value, CultureInfo.InvariantCulture);
            if (text == null)
            {
                return string.Empty;
            }

            return text;
        }

        private static bool HasLeadingZeros(string text)
        {
            int start = 0;
            if (start < text.Length && (text[start] == '+' || text[start] == '-'))
            {
                start++;
            }

            return start + 1 < text.Length && text[start] == '0' && char.IsDigit(text[start + 1]);
        }

        private static bool IsBooleanText(string text)
        {
            string trimmed = text.Trim();
            return string.Equals(trimmed, "TRUE", StringComparison.OrdinalIgnoreCase)
                || string.Equals(trimmed, "FALSE", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsDateTimeText(string text)
        {
            return DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out _);
        }

        private static bool IsDecimalText(string text)
        {
            if (HasLeadingZeros(text))
            {
                return false;
            }

            return decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
        }

        private static bool IsIntegerText(string text)
        {
            if (HasLeadingZeros(text))
            {
                return false;
            }

            return long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
        }

        private static bool IsNumeric(object? value)
        {
            return value is double || value is decimal || value is float || value is int || value is long;
        }

        private static object NumberValue(double number)
        {
            if (Math.Abs(number - Math.Truncate(number)) < 1e-9 && number >= long.MinValue && number <= long.MaxValue)
            {
                return (long)number;
            }

            return number;
        }

        private static object? ReadCellValue(XLCellValue value, IXLCell cell)
        {
            switch (value.Type)
            {
                case XLDataType.Blank:
                    return null;
                case XLDataType.Text:
                    return value.GetText();
                case XLDataType.Boolean:
                    return value.GetBoolean();
                case XLDataType.Number:
                    return NumberValue(value.GetNumber());
                case XLDataType.DateTime:
                    return DateTime.SpecifyKind(value.GetDateTime(), DateTimeKind.Utc).ToString(DateTimeFormat, CultureInfo.InvariantCulture);
                case XLDataType.TimeSpan:
                    return value.GetTimeSpan().ToString();
                case XLDataType.Error:
                    throw new InvalidOperationException("Cell '" + cell.Address + "' contains an error value.");
                default:
                    return value.ToString(CultureInfo.InvariantCulture);
            }
        }

        private static long ToLong(object? value, string columnName)
        {
            if (value is long l) { return l; }
            if (value is int i) { return i; }
            if (value is double d) { return (long)d; }
            if (value is decimal dec) { return (long)dec; }
            if (value is string s && long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed))
            {
                return parsed;
            }

            throw new InvalidOperationException(ColumnPrefix + columnName + "' is not a valid integer: '" + value!.ToString() + "'.");
        }

        private static string ToUtcString(object? value, string columnName)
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

        private static object? UnwrapValue(JsonValue value)
        {
            switch (value.GetValueKind())
            {
                case JsonValueKind.Null:
                    return null;
                case JsonValueKind.True:
                    return true;
                case JsonValueKind.False:
                    return false;
                case JsonValueKind.Number:
                    if (value.TryGetValue<long>(out long integer))
                    {
                        return integer;
                    }

                    return value.GetValue<double>();
                case JsonValueKind.String:
                    return value.GetValue<string>();
                default:
                    return value.GetValue<object>();
            }
        }
    }
}
