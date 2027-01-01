// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// A deterministic in-memory table with canonical column names. CSV and JSON inputs are parsed with the
    /// recipe's column mapping, and outputs are written back in the recipe's column order. Values are text so
    /// money and identifiers never pass through a binary floating-point type.
    /// </summary>
    public sealed class Table
    {
        private readonly List<string> columns;

        private readonly List<IReadOnlyDictionary<string, string?>> rows;

        private Table(List<string> columns, List<IReadOnlyDictionary<string, string?>> rows, List<string> sourceColumns)
        {
            this.columns = columns;
            this.rows = rows;
            SourceColumns = sourceColumns.AsReadOnly();
        }

        /// <summary>Gets the canonical columns in order.</summary>
        public IReadOnlyList<string> Columns => columns;

        /// <summary>Gets the row count.</summary>
        public int Count => rows.Count;

        /// <summary>Gets the rows keyed by canonical column.</summary>
        public IReadOnlyList<IReadOnlyDictionary<string, string?>> Rows => rows;

        /// <summary>
        /// The original file headers, before canonical mapping.
        /// </summary>
        public IReadOnlyList<string> SourceColumns { get; }

        /// <summary>
        /// Parses a date in the invariant ISO formats yyyy-MM-dd or the full ISO 8601 UTC form.
        /// </summary>
        /// <param name="row">The row.</param>
        /// <param name="column">The canonical column.</param>
        /// <param name="rowNumber">The 1-based row number for messages.</param>
        /// <returns>The parsed date/time in UTC.</returns>
        /// <exception cref="RecipeDataException">The value is missing or not a supported date.</exception>
        public static DateTimeOffset Date(IReadOnlyDictionary<string, string?> row, string column, int rowNumber)
        {
            string? value = Get(row, column);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new RecipeDataException("Row " + rowNumber + " is missing the required date for '" + column + "'.");
            }

            string text = value.Trim();
            if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTimeOffset parsed))
            {
                return parsed;
            }

            if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime local))
            {
                return new DateTimeOffset(DateTime.SpecifyKind(local, DateTimeKind.Utc));
            }

            throw new RecipeDataException("Row " + rowNumber + " has an invalid date in '" + column + "': " + value + ".");
        }

        /// <summary>
        /// Parses a decimal in the invariant culture.
        /// </summary>
        /// <param name="row">The row.</param>
        /// <param name="column">The canonical column.</param>
        /// <param name="rowNumber">The 1-based row number for messages.</param>
        /// <returns>The parsed decimal.</returns>
        /// <exception cref="RecipeDataException">The value is not a decimal.</exception>
        public static decimal Decimal(IReadOnlyDictionary<string, string?> row, string column, int rowNumber)
        {
            string? value = Get(row, column);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new RecipeDataException("Row " + rowNumber + " is missing the required decimal for '" + column + "'.");
            }

            if (!decimal.TryParse(value.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsed))
            {
                throw new RecipeDataException("Row " + rowNumber + " has an invalid decimal in '" + column + "': " + value + ".");
            }

            return parsed;
        }

        /// <summary>
        /// Returns the stable row fingerprint used by recipe manifests: row count plus a SHA-256 over the rows and
        /// columns in deterministic order.
        /// </summary>
        /// <returns>The uppercase SHA-256 hash.</returns>
        public string Fingerprint()
        {
            List<IReadOnlyDictionary<string, object?>> objects = new List<IReadOnlyDictionary<string, object?>>(rows.Count);
            for (int index = 0; index < rows.Count; index++)
            {
                Dictionary<string, object?> values = new Dictionary<string, object?>(rows[index].Count, StringComparer.Ordinal);
                foreach (KeyValuePair<string, string?> entry in rows[index])
                {
                    values[entry.Key] = entry.Value;
                }

                objects.Add(new ReadOnlyDictionary<string, object?>(values));
            }

            return RecipeResult.FingerprintRows(objects);
        }

        /// <summary>
        /// Builds a table from canonical columns and rows whose values are text, numbers or null.
        /// </summary>
        /// <param name="columns">The canonical columns, in order.</param>
        /// <param name="rows">The rows keyed by canonical column.</param>
        /// <returns>The table.</returns>
        /// <exception cref="ArgumentException">A column is blank or repeated, or a row is null.</exception>
        public static Table FromRows(
            IReadOnlyList<string> columns,
            IEnumerable<IReadOnlyDictionary<string, object?>> rows)
        {
            if (columns == null)
            {
                throw new ArgumentNullException(nameof(columns));
            }

            if (rows == null)
            {
                throw new ArgumentNullException(nameof(rows));
            }

            List<string> ordered = ValidateColumns(columns);
            List<IReadOnlyDictionary<string, string?>> copied = new List<IReadOnlyDictionary<string, string?>>();
            foreach (IReadOnlyDictionary<string, object?> row in rows)
            {
                if (row == null)
                {
                    throw new ArgumentException("A row is null.", nameof(rows));
                }

                copied.Add(CopyRow(row, ordered));
            }

            return new Table(ordered, copied, new List<string>(ordered));
        }

        /// <summary>
        /// Gets a value by canonical column name; a missing cell is null.
        /// </summary>
        /// <param name="row">The row.</param>
        /// <param name="column">The canonical column.</param>
        /// <returns>The text value or null.</returns>
        public static string? Get(IReadOnlyDictionary<string, string?> row, string column)
        {
            if (row == null)
            {
                throw new ArgumentNullException(nameof(row));
            }

            if (column == null)
            {
                throw new ArgumentNullException(nameof(column));
            }

            return row.TryGetValue(column, out string? value) ? value : null;
        }

        /// <summary>
        /// Parses CSV text and optionally maps canonical names to file headers.
        /// </summary>
        /// <param name="text">The CSV text; a UTF-8 BOM is accepted.</param>
        /// <param name="columns">The canonical-name to file-header mapping; null or empty means the headers are the canonical names.</param>
        /// <returns>The table with canonical columns.</returns>
        /// <exception cref="ArgumentException">The CSV is malformed or a mapped header is missing.</exception>
        public static Table ParseCsv(string text, IReadOnlyDictionary<string, string>? columns = null)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            List<List<string>> records = ParseRecords(text);
            if (records.Count == 0)
            {
                throw new ArgumentException("The CSV is empty; a header row is required.", nameof(text));
            }

            List<string> headers = records[0];
            Dictionary<string, string> mapping = CopyMapping(columns);
            List<string> ordered = BuildCsvHeaders(headers, mapping);
            List<IReadOnlyDictionary<string, string?>> rows = BuildCsvRows(records, headers, mapping);
            return new Table(ordered, rows, headers);
        }

        /// <summary>
        /// Parses a JSON array of objects and optionally maps canonical names to top-level properties.
        /// </summary>
        /// <param name="text">The JSON text.</param>
        /// <param name="columns">The canonical-name to property mapping; null or empty means the property names are the canonical names.</param>
        /// <returns>The table with canonical columns.</returns>
        /// <exception cref="ArgumentException">The JSON is malformed, not an array of objects, or a mapped property is missing.</exception>
        public static Table ParseJson(string text, IReadOnlyDictionary<string, string>? columns = null)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(text);
            }
            catch (JsonException exception)
            {
                LogMessage.Warning("ETL.Recipes.Table.ParseJson: the JSON is malformed.", exception, ("exceptionType", exception.GetType().Name));
                throw new ArgumentException("The JSON is malformed: " + exception.Message, nameof(text), exception);
            }

            using (document)
            {
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Array)
                {
                    throw new ArgumentException("The JSON must be an array of objects.", nameof(text));
                }

                Dictionary<string, string> mapping = CopyMapping(columns);
                List<string> canonical = mapping.Keys.ToList();
                canonical.Sort(StringComparer.Ordinal);
                List<string> properties = ReadJsonProperties(root);
                ValidateJsonColumns(canonical, mapping, properties);
                List<string> ordered = new List<string>(properties.Distinct(StringComparer.Ordinal));
                List<IReadOnlyDictionary<string, string?>> rows = ReadJsonRows(root);
                return new Table(ordered, rows, properties);
            }
        }

        /// <summary>
        /// Gets a non-null, non-empty text value, or throws with the row context.
        /// </summary>
        /// <param name="row">The row.</param>
        /// <param name="column">The canonical column.</param>
        /// <param name="rowNumber">The 1-based row number for messages.</param>
        /// <returns>The trimmed text value.</returns>
        /// <exception cref="RecipeDataException">The value is missing or blank.</exception>
        public static string Required(IReadOnlyDictionary<string, string?> row, string column, int rowNumber)
        {
            string? value = Get(row, column);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new RecipeDataException("Row " + rowNumber + " is missing the required value for '" + column + "'.");
            }

            return value.Trim();
        }

        /// <summary>
        /// Renders the table as RFC 4180 CSV with LF line endings and deterministic column order.
        /// </summary>
        /// <returns>The CSV text.</returns>
        public string ToCsv()
        {
            StringBuilder builder = new StringBuilder();
            WriteRecord(builder, columns);
            for (int index = 0; index < rows.Count; index++)
            {
                List<string?> values = new List<string?>(columns.Count);
                for (int columnIndex = 0; columnIndex < columns.Count; columnIndex++)
                {
                    values.Add(Get(rows[index], columns[columnIndex]));
                }

                WriteRecord(builder, values);
            }

            return builder.ToString();
        }

        /// <summary>
        /// Renders the table as a JSON array of objects with string or null values.
        /// </summary>
        /// <returns>The JSON text.</returns>
        public string ToJson()
        {
            using MemoryStream stream = new MemoryStream();
            using (Utf8JsonWriter writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            {
                writer.WriteStartArray();
                for (int index = 0; index < rows.Count; index++)
                {
                    writer.WriteStartObject();
                    for (int columnIndex = 0; columnIndex < columns.Count; columnIndex++)
                    {
                        string column = columns[columnIndex];
                        string? value = Get(rows[index], column);
                        if (value == null)
                        {
                            writer.WriteNull(column);
                        }
                        else
                        {
                            writer.WriteString(column, value);
                        }
                    }

                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
            }

            return Encoding.UTF8.GetString(stream.ToArray());
        }

        private static int AppendQuotedCharacter(string source, int index, StringBuilder field, ref bool inQuotes)
        {
            char current = source[index];
            if (current == '"')
            {
                if (index + 1 < source.Length && source[index + 1] == '"')
                {
                    field.Append('"');
                    return index + 2;
                }

                inQuotes = false;
                return index + 1;
            }

            field.Append(current);
            return index + 1;
        }

        private static int AppendRecord(
            List<List<string>> records,
            List<string> record,
            StringBuilder field,
            ref bool fieldWasQuoted,
            string source,
            int index)
        {
            if (source[index] == '\r' && index + 1 < source.Length && source[index + 1] == '\n')
            {
                index++;
            }

            record.Add(field.ToString());
            field.Clear();
            fieldWasQuoted = false;
            records.Add(record);
            return index + 1;
        }

        private static int AppendUnquotedCharacter(
            string source,
            int index,
            StringBuilder field,
            List<string> record,
            List<List<string>> records,
            ref bool inQuotes,
            ref bool fieldWasQuoted,
            out bool recordCompleted)
        {
            recordCompleted = false;
            char current = source[index];
            if (current == '"')
            {
                inQuotes = true;
                fieldWasQuoted = true;
                return index + 1;
            }

            if (current == ',')
            {
                record.Add(field.ToString());
                field.Clear();
                fieldWasQuoted = false;
                return index + 1;
            }

            if (current == '\r' || current == '\n')
            {
                recordCompleted = true;
                return AppendRecord(records, record, field, ref fieldWasQuoted, source, index);
            }

            field.Append(current);
            return index + 1;
        }

        private static List<string> BuildCsvHeaders(List<string> headers, Dictionary<string, string> mapping)
        {
            List<string> canonical = mapping.Keys.ToList();
            canonical.Sort(StringComparer.Ordinal);
            List<string> ordered = new List<string>(headers.Count);
            foreach (string header in headers)
            {
                string canonicalName = ResolveCanonical(header, mapping);
                if (ordered.Contains(canonicalName))
                {
                    throw new ArgumentException("The CSV has duplicate columns '" + canonicalName + "'.");
                }

                ordered.Add(canonicalName);
            }

            string? missing = canonical.FirstOrDefault(name => !ordered.Contains(name));
            if (missing != null)
            {
                throw new ArgumentException("The CSV is missing the mapped column '" + missing + "'.");
            }

            return ordered;
        }

        private static List<IReadOnlyDictionary<string, string?>> BuildCsvRows(
            List<List<string>> records,
            List<string> headers,
            Dictionary<string, string> mapping)
        {
            List<IReadOnlyDictionary<string, string?>> rows = new List<IReadOnlyDictionary<string, string?>>(records.Count - 1);
            for (int rowIndex = 1; rowIndex < records.Count; rowIndex++)
            {
                List<string> record = records[rowIndex];
                if (record.Count > headers.Count)
                {
                    throw new ArgumentException("The CSV row " + (rowIndex + 1) + " has " + record.Count + " cells but the header has " + headers.Count + ".");
                }

                Dictionary<string, string?> values = new Dictionary<string, string?>(StringComparer.Ordinal);
                for (int columnIndex = 0; columnIndex < headers.Count; columnIndex++)
                {
                    string canonicalName = ResolveCanonical(headers[columnIndex], mapping);
                    values[canonicalName] = columnIndex < record.Count ? record[columnIndex] : null;
                }

                rows.Add(new ReadOnlyDictionary<string, string?>(values));
            }

            return rows;
        }

        private static bool Contains(List<string> values, string value)
        {
            for (int index = 0; index < values.Count; index++)
            {
                if (string.Equals(values[index], value, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static string? ConvertCell(object? value)
        {
            return value switch
            {
                null => null,
                string text => text,
                decimal number => number.ToString(CultureInfo.InvariantCulture),
                int number => number.ToString(CultureInfo.InvariantCulture),
                long number => number.ToString(CultureInfo.InvariantCulture),
                bool flag => flag ? "true" : "false",
                _ => value.ToString() ?? throw new InvalidOperationException("The value could not be converted to a string.")
            };
        }

        private static string ConvertJsonValue(JsonElement value)
        {
            return value.ValueKind switch
            {
                JsonValueKind.Null => string.Empty,
                JsonValueKind.String => value.GetString() ?? throw new InvalidOperationException("The string value is missing."),
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                _ => value.GetRawText()
            };
        }

        private static Dictionary<string, string> CopyMapping(IReadOnlyDictionary<string, string>? columns)
        {
            Dictionary<string, string> copy = new Dictionary<string, string>(StringComparer.Ordinal);
            if (columns == null)
            {
                return copy;
            }

            foreach (KeyValuePair<string, string> entry in columns)
            {
                if (string.IsNullOrWhiteSpace(entry.Key))
                {
                    throw new ArgumentException("A canonical column name must not be empty.", nameof(columns));
                }

                if (string.IsNullOrWhiteSpace(entry.Value))
                {
                    throw new ArgumentException("The file header for '" + entry.Key + "' must not be empty.", nameof(columns));
                }

                copy[entry.Key] = entry.Value;
            }

            return copy;
        }

        private static IReadOnlyDictionary<string, string?> CopyRow(IReadOnlyDictionary<string, object?> row, List<string> ordered)
        {
            Dictionary<string, string?> values = new Dictionary<string, string?>(StringComparer.Ordinal);
            foreach (string column in ordered)
            {
                if (!row.TryGetValue(column, out object? value))
                {
                    throw new ArgumentException("The row is missing the column '" + column + "'.", nameof(row));
                }

                values[column] = ConvertCell(value);
            }

            return new ReadOnlyDictionary<string, string?>(values);
        }

        private static List<List<string>> ParseRecords(string text)
        {
            string source = text.Length > 0 && text[0] == '\uFEFF' ? text.Substring(1) : text;
            List<List<string>> records = new List<List<string>>();
            List<string> record = new List<string>();
            StringBuilder field = new StringBuilder();
            bool inQuotes = false;
            bool fieldWasQuoted = false;
            int index = 0;
            while (index < source.Length)
            {
                if (inQuotes)
                {
                    index = AppendQuotedCharacter(source, index, field, ref inQuotes);
                    continue;
                }

                index = AppendUnquotedCharacter(
                    source,
                    index,
                    field,
                    record,
                    records,
                    ref inQuotes,
                    ref fieldWasQuoted,
                    out bool recordCompleted);
                if (recordCompleted)
                {
                    record = new List<string>();
                }
            }

            if (inQuotes)
            {
                throw new ArgumentException("The CSV has an unterminated quoted field.", nameof(text));
            }

            if (field.Length > 0 || fieldWasQuoted || record.Count > 0)
            {
                record.Add(field.ToString());
                records.Add(record);
            }

            return records;
        }

        private static List<string> ReadJsonProperties(JsonElement root)
        {
            List<string> properties = new List<string>();
            if (root.GetArrayLength() > 0 && root[0].ValueKind == JsonValueKind.Object)
            {
                foreach (JsonProperty property in root[0].EnumerateObject())
                {
                    properties.Add(property.Name);
                }
            }

            return properties;
        }

        private static List<IReadOnlyDictionary<string, string?>> ReadJsonRows(JsonElement root)
        {
            List<IReadOnlyDictionary<string, string?>> rows = new List<IReadOnlyDictionary<string, string?>>(root.GetArrayLength());
            for (int index = 0; index < root.GetArrayLength(); index++)
            {
                JsonElement item = root[index];
                if (item.ValueKind != JsonValueKind.Object)
                {
                    throw new ArgumentException("The JSON array item " + index + " is not an object.");
                }

                Dictionary<string, string?> values = new Dictionary<string, string?>(StringComparer.Ordinal);
                foreach (JsonProperty property in item.EnumerateObject())
                {
                    values[property.Name] = ConvertJsonValue(property.Value);
                }

                rows.Add(new ReadOnlyDictionary<string, string?>(values));
            }

            return rows;
        }

        private static string ResolveCanonical(string header, Dictionary<string, string> mapping)
        {
            string? match = mapping
                .Where(entry => string.Equals(entry.Value, header, StringComparison.Ordinal))
                .Select(entry => entry.Key)
                .FirstOrDefault();
            if (match == null)
            {
                return header;
            }

            return match;
        }

        private static List<string> ValidateColumns(IReadOnlyList<string> columns)
        {
            List<string> ordered = new List<string>(columns.Count);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string column in columns)
            {
                if (string.IsNullOrWhiteSpace(column))
                {
                    throw new ArgumentException("A column name must not be empty.", nameof(columns));
                }

                if (!seen.Add(column))
                {
                    throw new ArgumentException("The column '" + column + "' is repeated.", nameof(columns));
                }

                ordered.Add(column);
            }

            return ordered;
        }

        private static void ValidateJsonColumns(
            List<string> canonical,
            Dictionary<string, string> mapping,
            List<string> properties)
        {
            string? missing = canonical.FirstOrDefault(name => !Contains(properties, mapping.TryGetValue(name, out string? configured) ? configured : name));
            if (missing != null)
            {
                string property = mapping.TryGetValue(missing, out string? configured) ? configured : missing;
                throw new ArgumentException("The JSON is missing the mapped property '" + property + "' for canonical column '" + missing + "'.");
            }
        }

        private static void WriteRecord(StringBuilder builder, IReadOnlyList<string?> values)
        {
            for (int index = 0; index < values.Count; index++)
            {
                if (index > 0)
                {
                    builder.Append(',');
                }

                string? value = values[index];
                if (value == null)
                {
                    continue;
                }

                bool quote = value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0;
                if (quote)
                {
                    builder.Append('"');
                    for (int characterIndex = 0; characterIndex < value.Length; characterIndex++)
                    {
                        if (value[characterIndex] == '"')
                        {
                            builder.Append('"');
                        }

                        builder.Append(value[characterIndex]);
                    }

                    builder.Append('"');
                }
                else
                {
                    builder.Append(value);
                }
            }

            builder.Append('\n');
        }
    }
}