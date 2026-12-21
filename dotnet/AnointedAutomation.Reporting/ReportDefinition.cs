// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Reporting
{
    /// <summary>
    /// The group key fields and output columns of a report, in column order.
    /// </summary>
    public sealed class ReportDefinition
    {
        /// <summary>
        /// Creates a report definition.
        /// </summary>
        /// <param name="groupBy">The group key field names. Not null, not empty, no blank entries.</param>
        /// <param name="columns">The output columns, in column order. Not null; headers must be unique; a Key
        /// column's field must appear in <paramref name="groupBy"/>.</param>
        /// <exception cref="ArgumentNullException"><paramref name="groupBy"/> or <paramref name="columns"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="groupBy"/> is empty or has a blank entry; two columns
        /// share a header; or a Key column's field is not in <paramref name="groupBy"/>.</exception>
        public ReportDefinition(IReadOnlyList<string> groupBy, IReadOnlyList<ReportColumn> columns)
        {
            if (groupBy == null)
            {
                throw new ArgumentNullException(nameof(groupBy));
            }

            if (columns == null)
            {
                throw new ArgumentNullException(nameof(columns));
            }

            groupBy = new List<string>(groupBy).AsReadOnly();
            columns = new List<ReportColumn>(columns).AsReadOnly();

            if (groupBy.Count == 0)
            {
                throw new ArgumentException("At least one group key field is required.", nameof(groupBy));
            }

            HashSet<string> groupKeyFields = ValidateGroupBy(groupBy);
            ValidateColumns(columns, groupKeyFields);

            Columns = columns;
            GroupBy = groupBy;
        }

        /// <summary>Gets the output columns, in column order.</summary>
        public IReadOnlyList<ReportColumn> Columns { get; }

        /// <summary>Gets the group key field names, in grouping order.</summary>
        public IReadOnlyList<string> GroupBy { get; }

        private static void ValidateColumns(IReadOnlyList<ReportColumn> columns, HashSet<string> groupKeyFields)
        {
            HashSet<string> headers = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < columns.Count; index++)
            {
                ReportColumn column = columns[index];
                if (column == null)
                {
                    throw new ArgumentException("A column at index " + index + " must not be null.", nameof(columns));
                }

                if (!headers.Add(column.Header))
                {
                    throw new ArgumentException("Duplicate column header: " + column.Header, nameof(columns));
                }

                if (column.IsKey && column.Field != null && !groupKeyFields.Contains(column.Field))
                {
                    throw new ArgumentException("A Key column's field '" + column.Field + "' is not in groupBy.", nameof(columns));
                }
            }
        }

        private static HashSet<string> ValidateGroupBy(IReadOnlyList<string> groupBy)
        {
            HashSet<string> groupKeyFields = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < groupBy.Count; index++)
            {
                string field = groupBy[index];
                if (field == null)
                {
                    throw new ArgumentException("A group key field name must not be null.", nameof(groupBy));
                }

                if (field.Length == 0 || field.Trim().Length == 0)
                {
                    throw new ArgumentException("A group key field name must not be blank.", nameof(groupBy));
                }

                groupKeyFields.Add(field);
            }

            return groupKeyFields;
        }
    }
}
