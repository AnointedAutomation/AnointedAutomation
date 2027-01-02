// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;


namespace AnointedAutomation.ETL
{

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

}
