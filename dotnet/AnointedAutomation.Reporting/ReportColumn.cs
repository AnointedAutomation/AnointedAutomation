// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Reporting
{
    /// <summary>
    /// One output column of a <see cref="ReportDefinition"/>: either a group key value or an aggregate over
    /// a group's rows.
    /// </summary>
    public sealed class ReportColumn
    {
        private ReportColumn(string header, string? field, AggregateKind kind, bool isKey)
        {
            if (header == null)
            {
                throw new ArgumentNullException(nameof(header));
            }

            if (header.Length == 0 || header.Trim().Length == 0)
            {
                throw new ArgumentException("A header must not be blank.", nameof(header));
            }

            Header = header;
            Field = field;
            Kind = kind;
            IsKey = isKey;
        }

        /// <summary>Gets the source field name, or null for a <see cref="AggregateKind.Count"/> column with no field.</summary>
        public string? Field { get; }

        /// <summary>Gets the column header shown in the output table.</summary>
        public string Header { get; }

        /// <summary>Gets whether this column shows a group key value.</summary>
        public bool IsKey { get; }

        /// <summary>Gets the aggregate kind.</summary>
        public AggregateKind Kind { get; }

        /// <summary>
        /// Creates an aggregate column.
        /// </summary>
        /// <param name="header">The column header. Not null or blank.</param>
        /// <param name="kind">The aggregate kind.</param>
        /// <param name="field">The source field name, or null only when <paramref name="kind"/> is <see cref="AggregateKind.Count"/>.</param>
        /// <returns>An aggregate column.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="header"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="header"/> is blank; or <paramref name="kind"/> is not <see cref="AggregateKind.Count"/> and <paramref name="field"/> is null.</exception>
        public static ReportColumn Aggregate(string header, AggregateKind kind, string? field)
        {
            if (header == null)
            {
                throw new ArgumentNullException(nameof(header));
            }

            if (header.Length == 0 || header.Trim().Length == 0)
            {
                throw new ArgumentException("A header must not be blank.", nameof(header));
            }

            if (kind != AggregateKind.Count && field == null)
            {
                throw new ArgumentException("A " + kind + " column requires a field.", nameof(field));
            }

            return new ReportColumn(header, field, kind, false);
        }

        /// <summary>
        /// Creates a key column that shows the group key value for <paramref name="field"/>.
        /// </summary>
        /// <param name="field">The group key field name. Not null or blank.</param>
        /// <param name="header">The column header. Not null or blank.</param>
        /// <returns>A key column.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="field"/> or <paramref name="header"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="field"/> or <paramref name="header"/> is blank.</exception>
        public static ReportColumn Key(string field, string header)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            if (field.Length == 0 || field.Trim().Length == 0)
            {
                throw new ArgumentException("A field name must not be blank.", nameof(field));
            }

            return new ReportColumn(header, field, AggregateKind.Count, true);
        }
    }
}
