// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;


namespace AnointedAutomation.ETL
{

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

}
