// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AnointedAutomation.ETL
{
    /// <summary>Thrown when an export column map or an export file does not match its declared columns.</summary>
    public sealed class ExportColumnException : Exception
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">What is wrong.</param>
        public ExportColumnException(string message)
            : base(message)
        {
        }
    }

    /// <summary>
    /// One declared column of an export column map: the CSV column name and what the reader does with it.
    /// </summary>
    public sealed class ExportColumn
    {
        private static readonly HashSet<string> AllowedProperties = new HashSet<string>(StringComparer.Ordinal)
        {
            "ProviderId",
            "RecordId",
            "Currency",
            "Amount",
            "Date"
        };

        /// <summary>Creates a column declaration.</summary>
        /// <param name="name">The CSV column name. Not null or blank.</param>
        /// <param name="recordKind">The record kind the column feeds, or null when the column is dropped.</param>
        /// <param name="property">The record property the column feeds, or null.</param>
        /// <param name="required">True when the column must be present in every row.</param>
        /// <param name="sensitive">True when the column holds a card number or bank account number and is dropped at parse time.</param>
        /// <param name="timeZone">The time zone for a Date column, or null.</param>
        /// <param name="format">The exact format for a Date column, or null.</param>
        public ExportColumn(string name, ExportRecordKind? recordKind, string? property, bool required, bool sensitive, string? timeZone, string? format = null)
        {
            ValidateName(name);
            ValidateMapping(name, recordKind, property, required, sensitive);
            ValidateTimeZone(name, property, timeZone);
            ValidateFormat(name, format);

            Name = name;
            RecordKind = recordKind;
            Property = property;
            Required = required;
            Sensitive = sensitive;
            TimeZone = timeZone;
            Format = format;
        }

        /// <summary>Gets the CSV column name.</summary>
        public string Name { get; }

        /// <summary>Gets the record kind the column feeds, or null.</summary>
        public ExportRecordKind? RecordKind { get; }

        /// <summary>Gets the record property the column feeds, or null.</summary>
        public string? Property { get; }

        /// <summary>Gets whether the column must be present in every row.</summary>
        public bool Required { get; }

        /// <summary>Gets whether the column holds sensitive data and is dropped at parse time.</summary>
        public bool Sensitive { get; }

        /// <summary>Gets the time zone for a Date column, or null.</summary>
        public string? TimeZone { get; }

        /// <summary>Gets the exact format for a Date column, or null to use invariant parsing.</summary>
        public string? Format { get; }

        private static void ValidateName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("The column name must not be empty.", nameof(name));
            }
        }

        private static void ValidateMapping(string name, ExportRecordKind? recordKind, string? property, bool required, bool sensitive)
        {
            if (sensitive)
            {
                ValidateNotSensitive(name, recordKind, property);
            }

            if (recordKind != null && property == null)
            {
                throw new ArgumentException("A column that maps to a record must name the record property: '" + name + "'.", nameof(name));
            }

            if (property != null)
            {
                ValidateProperty(name, property);
            }

            if (required)
            {
                ValidateRequired(name, recordKind, property);
            }
        }

        private static void ValidateNotSensitive(string name, ExportRecordKind? recordKind, string? property)
        {
            if (recordKind != null || property != null)
            {
                throw new ArgumentException("A sensitive column is dropped at parse time and must not map to a record: '" + name + "'.", nameof(name));
            }
        }

        private static void ValidateProperty(string name, string property)
        {
            if (!AllowedProperties.Contains(property))
            {
                throw new ArgumentException("Unknown record property '" + property + "' for column '" + name + "'.", nameof(property));
            }
        }

        private static void ValidateFormat(string name, string? format)
        {
            if (format != null && string.IsNullOrWhiteSpace(format))
            {
                throw new ArgumentException("A date format must not be blank: '" + name + "'.", nameof(format));
            }
        }

        private static void ValidateRequired(string name, ExportRecordKind? recordKind, string? property)
        {
            if (recordKind == null || property == null)
            {
                throw new ArgumentException("A required column must map to a record property: '" + name + "'.", nameof(name));
            }
        }

        private static void ValidateTimeZone(string name, string? property, string? timeZone)
        {
            if (timeZone == null)
            {
                if (string.Equals(property, "Date", StringComparison.Ordinal))
                {
                    throw new ArgumentException("A Date column must declare a time zone: '" + name + "'.");
                }

                return;
            }

            if (!string.Equals(property, "Date", StringComparison.Ordinal))
            {
                throw new ArgumentException("Only a Date column may declare a time zone: '" + name + "'.", nameof(timeZone));
            }

            ExportDateTime.ResolveTimeZone(timeZone);
        }
    }

    /// <summary>A versioned export column map: the declared columns of one export file shape.</summary>
    public sealed class ExportColumnMap
    {
        /// <summary>Creates a column map.</summary>
        /// <param name="name">The map name, for example <c>processor-payouts</c>.</param>
        /// <param name="version">The map version, for example <c>1</c>.</param>
        /// <param name="source">The export source name, for example <c>ProcessorPayout</c>.</param>
        /// <param name="columns">The declared columns. Not null.</param>
        public ExportColumnMap(string name, string version, string source, IReadOnlyList<ExportColumn> columns)
        {
            ValidateName(name);
            ValidateVersion(version);
            ValidateSource(source);
            ValidateColumns(columns);

            Name = name;
            Version = version;
            Source = source;
            Columns = new List<ExportColumn>(columns);
        }

        /// <summary>Gets the map name.</summary>
        public string Name { get; }

        /// <summary>Gets the map version.</summary>
        public string Version { get; }

        /// <summary>Gets the export source name.</summary>
        public string Source { get; }

        /// <summary>Gets the declared columns, in declaration order.</summary>
        public IReadOnlyList<ExportColumn> Columns { get; }

        private static void ValidateName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("The map name must not be empty.", nameof(name));
            }
        }

        private static void ValidateVersion(string version)
        {
            if (string.IsNullOrWhiteSpace(version))
            {
                throw new ArgumentException("The map version must not be empty.", nameof(version));
            }
        }

        private static void ValidateSource(string source)
        {
            if (string.IsNullOrWhiteSpace(source))
            {
                throw new ArgumentException("The map source must not be empty.", nameof(source));
            }
        }

        private static void ValidateColumns(IReadOnlyList<ExportColumn> columns)
        {
            if (columns == null)
            {
                throw new ArgumentNullException(nameof(columns));
            }

            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < columns.Count; index++)
            {
                ExportColumn column = columns[index];
                if (column == null)
                {
                    throw new ArgumentException("The column list must not contain null.", nameof(columns));
                }

                if (!names.Add(column.Name))
                {
                    throw new ArgumentException("Duplicate column '" + column.Name + "'.");
                }
            }
        }
    }

    /// <summary>Loads versioned export column maps from JSON.</summary>
    public static class ExportColumnMapLoader
    {
        /// <summary>Deserializes and validates an export column map from JSON.</summary>
        /// <param name="json">The map JSON. Not null or blank.</param>
        /// <returns>The validated column map.</returns>
        /// <exception cref="ArgumentException"><paramref name="json"/> is null or blank.</exception>
        /// <exception cref="JsonException">The JSON is not valid.</exception>
        /// <exception cref="ExportColumnException">A declared column is not valid.</exception>
        public static ExportColumnMap Load(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("The column map JSON must not be null or blank.", nameof(json));
            }

            ExportColumnMapJson? dto = JsonSerializer.Deserialize<ExportColumnMapJson>(json);
            if (dto == null)
            {
                throw new ExportColumnException("The column map JSON must not be null.");
            }

            if (string.IsNullOrWhiteSpace(dto.Name))
            {
                throw new ExportColumnException("The column map name must not be empty.");
            }

            if (string.IsNullOrWhiteSpace(dto.Version))
            {
                throw new ExportColumnException("The column map version must not be empty.");
            }

            if (string.IsNullOrWhiteSpace(dto.Source))
            {
                throw new ExportColumnException("The column map source must not be empty.");
            }

            List<ExportColumn> columns = new List<ExportColumn>();
            if (dto.Columns != null)
            {
                for (int index = 0; index < dto.Columns.Count; index++)
                {
                    columns.Add(ToColumn(dto.Columns[index], index));
                }
            }

            return new ExportColumnMap(dto.Name, dto.Version, dto.Source, columns);
        }

        /// <summary>Loads an export column map from a file.</summary>
        /// <param name="path">The map JSON file path.</param>
        /// <returns>The validated column map.</returns>
        /// <exception cref="ArgumentException"><paramref name="path"/> is null.</exception>
        /// <exception cref="ExportColumnException">The file is not a column map.</exception>
        public static ExportColumnMap LoadFile(string path)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            string json = File.ReadAllText(path);
            return Load(json);
        }

        private static ExportColumn ToColumn(ExportColumnJsonDto? dto, int index)
        {
            if (dto == null)
            {
                throw new ExportColumnException("Column " + (index + 1) + " must not be null.");
            }

            if (string.IsNullOrWhiteSpace(dto.Name))
            {
                throw new ExportColumnException("Column " + (index + 1) + " must have a name.");
            }

            ExportRecordKind? recordKind = null;
            if (dto.Record != null)
            {
                if (!Enum.TryParse<ExportRecordKind>(dto.Record, ignoreCase: true, out ExportRecordKind parsed) || parsed == ExportRecordKind.Unknown)
                {
                    throw new ExportColumnException("Unknown record kind '" + dto.Record + "' for column '" + dto.Name + "'.");
                }

                recordKind = parsed;
            }

            return new ExportColumn(dto.Name, recordKind, dto.Property, dto.Required, dto.Sensitive, dto.TimeZone, dto.Format);
        }
    }

    /// <summary>A JSON DTO for one column of an export column map.</summary>
    internal sealed class ExportColumnJsonDto
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("record")]
        public string? Record { get; set; }

        [JsonPropertyName("property")]
        public string? Property { get; set; }

        [JsonPropertyName("required")]
        public bool Required { get; set; }

        [JsonPropertyName("sensitive")]
        public bool Sensitive { get; set; }

        [JsonPropertyName("timeZone")]
        public string? TimeZone { get; set; }

        [JsonPropertyName("format")]
        public string? Format { get; set; }
    }

    /// <summary>A JSON DTO for an export column map.</summary>
    internal sealed class ExportColumnMapJson
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("version")]
        public string? Version { get; set; }

        [JsonPropertyName("source")]
        public string? Source { get; set; }

        [JsonPropertyName("columns")]
        public List<ExportColumnJsonDto>? Columns { get; set; }
    }
}
