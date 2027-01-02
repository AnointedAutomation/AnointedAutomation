// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AnointedAutomation.ETL
{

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
}
