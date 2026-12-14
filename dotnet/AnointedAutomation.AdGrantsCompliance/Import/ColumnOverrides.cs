// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance.Import
{
    /// <summary>
    /// The header text to read a canonical column from, for an export whose language is not English. A canonical column
    /// with no override is read from the English header text of <see cref="ColumnMap"/>. Setting an override replaces
    /// the earlier one for the same report and column.
    /// </summary>
    public sealed class ColumnOverrides
    {
        private readonly Dictionary<ReportType, Dictionary<string, string>> _headers =
            new Dictionary<ReportType, Dictionary<string, string>>();

        /// <summary>Sets the header text a canonical column is read from.</summary>
        /// <param name="report">The report the column is in. <see cref="ReportType.None"/> is rejected.</param>
        /// <param name="canonicalColumn">The canonical column name. Must be a column of the report. Not null or blank.</param>
        /// <param name="actualHeader">The header text the export writes. Not null or blank.</param>
        /// <exception cref="ArgumentException">
        /// The report is <see cref="ReportType.None"/>, the canonical name is not a column of the report, the canonical
        /// name is null or blank, or the header is null or blank.
        /// </exception>
        public void Set(ReportType report, string canonicalColumn, string actualHeader)
        {
            if (report == ReportType.None)
            {
                throw new ArgumentException("A column override needs a report other than None.", nameof(report));
            }
            if (string.IsNullOrWhiteSpace(canonicalColumn))
            {
                throw new ArgumentException("A column override needs the canonical column name.", nameof(canonicalColumn));
            }
            if (string.IsNullOrWhiteSpace(actualHeader))
            {
                throw new ArgumentException("A column override needs the header text.", nameof(actualHeader));
            }

            IReadOnlyDictionary<string, string> columns = ColumnMap.For(report);
            if (!columns.ContainsKey(canonicalColumn))
            {
                throw new ArgumentException(
                    "The " + report.ToString() + " report has no column '" + canonicalColumn + "'.",
                    nameof(canonicalColumn));
            }

            Dictionary<string, string>? headers;
            if (!_headers.TryGetValue(report, out headers))
            {
                headers = new Dictionary<string, string>(StringComparer.Ordinal);
                _headers.Add(report, headers);
            }

            headers[canonicalColumn] = actualHeader.Trim();
        }

        /// <summary>The header text a canonical column is read from, which is the English text when no override is set.</summary>
        /// <param name="report">The report the column is in.</param>
        /// <param name="canonicalColumn">The canonical column name.</param>
        /// <returns>The header text to look for.</returns>
        internal string Header(ReportType report, string canonicalColumn)
        {
            Dictionary<string, string>? headers;
            if (_headers.TryGetValue(report, out headers))
            {
                string? header;
                if (headers.TryGetValue(canonicalColumn, out header))
                {
                    return header;
                }
            }

            return ColumnMap.For(report)[canonicalColumn];
        }
    }
}
