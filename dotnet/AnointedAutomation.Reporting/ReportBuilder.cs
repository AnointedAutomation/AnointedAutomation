// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Reporting
{
    /// <summary>
    /// Builds a <see cref="ReportTable"/> by grouping rows and computing aggregates in one pass.
    /// </summary>
    public static class ReportBuilder
    {
        /// <summary>
        /// Groups <paramref name="rows"/> by the definition's key fields and computes each column's aggregate
        /// per group, in first-appearance group order.
        /// </summary>
        /// <param name="definition">The group key fields and output columns. Not null.</param>
        /// <param name="rows">The input rows, each keyed by field name. Not null; no null rows.</param>
        /// <returns>A report table with one header row and one data row per group.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="definition"/> or <paramref name="rows"/> is null.</exception>
        /// <exception cref="ArgumentException">A row at an index is null; the message names the 0-based index.</exception>
        /// <exception cref="ReportException">A numeric aggregate finds a value that is not <c>decimal</c>, <c>int</c> or <c>long</c>; the message names the row index and field.</exception>
        public static ReportTable Build(
            ReportDefinition definition,
            IReadOnlyList<IReadOnlyDictionary<string, object?>> rows)
        {
            ValidateArguments(definition, rows);

            ColumnLayout layout = new ColumnLayout(definition);
            GroupRows(rows, definition.GroupBy, layout, out Dictionary<GroupKey, Accumulator> groups, out List<GroupKey> order);

            List<string> headers = BuildHeaders(definition, layout.Count);
            List<IReadOnlyList<object?>> outputRows = BuildOutputRows(order, groups, definition.GroupBy, layout);
            return new ReportTable(headers, outputRows.AsReadOnly());
        }

        private static List<object?> BuildCells(
            GroupKey key,
            Accumulator accumulator,
            IReadOnlyList<string> groupBy,
            ColumnLayout layout)
        {
            List<object?> cells = new List<object?>(layout.Count);
            for (int columnIndex = 0; columnIndex < layout.Count; columnIndex++)
            {
                if (layout.IsKey[columnIndex])
                {
                    int keyIndex = IndexOf(groupBy, layout.Fields[columnIndex]);
                    cells.Add(key.Values[keyIndex]);
                }
                else
                {
                    cells.Add(accumulator.GetResult(columnIndex, layout.Kinds[columnIndex]));
                }
            }

            return cells;
        }

        private static List<string> BuildHeaders(ReportDefinition definition, int columnCount)
        {
            List<string> headers = new List<string>(columnCount);
            for (int columnIndex = 0; columnIndex < columnCount; columnIndex++)
            {
                headers.Add(definition.Columns[columnIndex].Header);
            }

            return headers;
        }

        private static List<IReadOnlyList<object?>> BuildOutputRows(
            List<GroupKey> order,
            Dictionary<GroupKey, Accumulator> groups,
            IReadOnlyList<string> groupBy,
            ColumnLayout layout)
        {
            List<IReadOnlyList<object?>> outputRows = new List<IReadOnlyList<object?>>(order.Count);
            for (int orderIndex = 0; orderIndex < order.Count; orderIndex++)
            {
                GroupKey key = order[orderIndex];
                Accumulator accumulator = groups[key];
                List<object?> cells = BuildCells(key, accumulator, groupBy, layout);
                outputRows.Add(cells.AsReadOnly());
            }

            return outputRows;
        }

        private static void GroupRows(
            IReadOnlyList<IReadOnlyDictionary<string, object?>> rows,
            IReadOnlyList<string> groupBy,
            ColumnLayout layout,
            out Dictionary<GroupKey, Accumulator> groups,
            out List<GroupKey> order)
        {
            groups = new Dictionary<GroupKey, Accumulator>();
            order = new List<GroupKey>();

            for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                IReadOnlyDictionary<string, object?> row = rows[rowIndex];
                GroupKey key = new GroupKey(ReadKey(row, groupBy));
                if (!groups.TryGetValue(key, out Accumulator? accumulator))
                {
                    accumulator = new Accumulator(layout);
                    groups[key] = accumulator;
                    order.Add(key);
                }

                accumulator.AddRow(row, rowIndex);
            }
        }

        private static int IndexOf(IReadOnlyList<string> list, string? value)
        {
            for (int index = 0; index < list.Count; index++)
            {
                if (string.Equals(list[index], value, StringComparison.Ordinal))
                {
                    return index;
                }
            }

            return -1;
        }

        private static object?[] ReadKey(IReadOnlyDictionary<string, object?> row, IReadOnlyList<string> groupBy)
        {
            object?[] keyValues = new object?[groupBy.Count];
            for (int keyIndex = 0; keyIndex < groupBy.Count; keyIndex++)
            {
                row.TryGetValue(groupBy[keyIndex], out object? value);
                keyValues[keyIndex] = value;
            }

            return keyValues;
        }

        private static void ValidateArguments(
            ReportDefinition definition,
            IReadOnlyList<IReadOnlyDictionary<string, object?>> rows)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (rows == null)
            {
                throw new ArgumentNullException(nameof(rows));
            }

            for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                if (rows[rowIndex] == null)
                {
                    throw new ArgumentException("Row " + rowIndex + " is null.", nameof(rows));
                }
            }
        }

        private sealed class Accumulator
        {
            private readonly int columnCount;
            private readonly string?[] fields;
            private readonly bool[] isKey;
            private readonly AggregateKind[] kinds;
            private readonly decimal?[] maxs;
            private readonly decimal?[] mins;
            private readonly int[] nonNullCounts;
            private readonly decimal?[] sums;

            private int rowCount;

            public Accumulator(ColumnLayout layout)
            {
                columnCount = layout.Count;
                fields = layout.Fields;
                isKey = layout.IsKey;
                kinds = layout.Kinds;
                maxs = new decimal?[columnCount];
                mins = new decimal?[columnCount];
                nonNullCounts = new int[columnCount];
                sums = new decimal?[columnCount];
            }

            public void AddRow(IReadOnlyDictionary<string, object?> row, int rowIndex)
            {
                rowCount++;

                for (int columnIndex = 0; columnIndex < columnCount; columnIndex++)
                {
                    if (!isKey[columnIndex])
                    {
                        AddColumn(row, rowIndex, columnIndex);
                    }
                }
            }

            public object? GetResult(int columnIndex, AggregateKind kind)
            {
                if (kind == AggregateKind.Count)
                {
                    if (fields[columnIndex] == null)
                    {
                        return rowCount;
                    }

                    return nonNullCounts[columnIndex];
                }

                if (kind == AggregateKind.Sum)
                {
                    return sums[columnIndex];
                }

                if (kind == AggregateKind.Min)
                {
                    return mins[columnIndex];
                }

                if (kind == AggregateKind.Max)
                {
                    return maxs[columnIndex];
                }

                if (kind == AggregateKind.Average)
                {
                    int count = nonNullCounts[columnIndex];
                    if (count == 0)
                    {
                        return null;
                    }

                    decimal? currentSum = sums[columnIndex];
                    if (currentSum == null)
                    {
                        return null;
                    }

                    return currentSum.Value / count;
                }

                return null;
            }

            private void AddColumn(IReadOnlyDictionary<string, object?> row, int rowIndex, int columnIndex)
            {
                AggregateKind kind = kinds[columnIndex];
                string? field = fields[columnIndex];
                if (kind == AggregateKind.Count)
                {
                    CountCell(row, columnIndex, field);
                    return;
                }

                AddNumericCell(row, rowIndex, columnIndex, kind, field);
            }

            private void AddNumericCell(
                IReadOnlyDictionary<string, object?> row,
                int rowIndex,
                int columnIndex,
                AggregateKind kind,
                string? field)
            {
                object? value = null;
                if (field != null)
                {
                    row.TryGetValue(field, out value);
                }

                if (value == null)
                {
                    return;
                }

                nonNullCounts[columnIndex]++;
                decimal decimalValue = ToDecimal(value, rowIndex, field!);
                if (kind == AggregateKind.Sum || kind == AggregateKind.Average)
                {
                    AddSum(columnIndex, decimalValue);
                }

                if (kind == AggregateKind.Min)
                {
                    UpdateMin(columnIndex, decimalValue);
                }

                if (kind == AggregateKind.Max)
                {
                    UpdateMax(columnIndex, decimalValue);
                }
            }

            private void AddSum(int columnIndex, decimal value)
            {
                decimal? currentSum = sums[columnIndex];
                if (currentSum == null)
                {
                    sums[columnIndex] = value;
                    return;
                }

                sums[columnIndex] = currentSum.Value + value;
            }

            private void CountCell(IReadOnlyDictionary<string, object?> row, int columnIndex, string? field)
            {
                if (field == null)
                {
                    return;
                }

                object? value = null;
                row.TryGetValue(field, out value);
                if (value != null)
                {
                    nonNullCounts[columnIndex]++;
                }
            }

            private static decimal ToDecimal(object? value, int rowIndex, string field)
            {
                if (value == null)
                {
                    throw new ArgumentException("Value must not be null.", nameof(value));
                }

                Type type = value.GetType();
                if (type == typeof(decimal))
                {
                    return (decimal)value;
                }

                if (type == typeof(int))
                {
                    return (int)value;
                }

                if (type == typeof(long))
                {
                    return (long)value;
                }

                throw new ReportException(rowIndex, field);
            }

            private void UpdateMax(int columnIndex, decimal value)
            {
                decimal? currentMax = maxs[columnIndex];
                if (currentMax == null || value > currentMax.Value)
                {
                    maxs[columnIndex] = value;
                }
            }

            private void UpdateMin(int columnIndex, decimal value)
            {
                decimal? currentMin = mins[columnIndex];
                if (currentMin == null || value < currentMin.Value)
                {
                    mins[columnIndex] = value;
                }
            }
        }

        private sealed class ColumnLayout
        {
            public ColumnLayout(ReportDefinition definition)
            {
                Count = definition.Columns.Count;
                Fields = new string?[Count];
                IsKey = new bool[Count];
                Kinds = new AggregateKind[Count];
                for (int columnIndex = 0; columnIndex < Count; columnIndex++)
                {
                    ReportColumn column = definition.Columns[columnIndex];
                    Fields[columnIndex] = column.Field;
                    IsKey[columnIndex] = column.IsKey;
                    Kinds[columnIndex] = column.Kind;
                }
            }

            public int Count { get; }

            public string?[] Fields { get; }

            public bool[] IsKey { get; }

            public AggregateKind[] Kinds { get; }
        }

        private sealed class GroupKey : IEquatable<GroupKey>
        {
            private readonly object?[] values;

            public GroupKey(object?[] values)
            {
                this.values = values;
            }

            public object?[] Values
            {
                get { return values; }
            }

            public override bool Equals(object? obj)
            {
                return Equals(obj as GroupKey);
            }

            public bool Equals(GroupKey? other)
            {
                if (other == null)
                {
                    return false;
                }

                if (ReferenceEquals(this, other))
                {
                    return true;
                }

                if (values.Length != other.values.Length)
                {
                    return false;
                }

                for (int index = 0; index < values.Length; index++)
                {
                    if (!object.Equals(values[index], other.values[index]))
                    {
                        return false;
                    }
                }

                return true;
            }

            public override int GetHashCode()
            {
                int hash = 17;
                for (int index = 0; index < values.Length; index++)
                {
                    object? item = values[index];
                    hash = hash * 31 + (item == null ? 0 : item.GetHashCode());
                }

                return hash;
            }
        }
    }
}
