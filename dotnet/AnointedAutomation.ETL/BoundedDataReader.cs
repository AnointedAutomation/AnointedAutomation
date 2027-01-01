// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{
    /// <summary>
    /// Reads an <see cref="IDataReader"/> in bounded batches without materializing the whole result set.
    /// Each yielded batch holds at most <c>batchSize</c> rows; rows are copied into detached arrays so the
    /// reader can advance.
    /// </summary>
    public static class BoundedDataReader
    {
        /// <summary>The default number of rows per batch.</summary>
        public const int DefaultBatchSize = 1000;

        /// <summary>
        /// Yields successive bounded batches of rows read from <paramref name="reader"/>.
        /// </summary>
        /// <param name="reader">The source reader. Must not be null.</param>
        /// <param name="batchSize">Maximum rows per batch. Must be positive.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>An async sequence of row batches.</returns>
        public static IAsyncEnumerable<IReadOnlyList<object?[]>> ReadBatchesAsync(
            IDataReader reader,
            int batchSize = DefaultBatchSize,
            CancellationToken cancellationToken = default)
        {
            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }
            if (batchSize <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(batchSize), "Batch size must be positive.");
            }
            return ReadBatchesCoreAsync(reader, batchSize, cancellationToken);
        }

        private static async IAsyncEnumerable<IReadOnlyList<object?[]>> ReadBatchesCoreAsync(
            IDataReader reader,
            int batchSize,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            int fieldCount = reader.FieldCount;
            List<object?[]> batch = new List<object?[]>(batchSize);
            while (reader.Read())
            {
                cancellationToken.ThrowIfCancellationRequested();
                object[] values = new object[fieldCount];
                reader.GetValues(values);
                object?[] row = new object?[fieldCount];
                for (int i = 0; i < fieldCount; i++)
                {
                    row[i] = values[i] == DBNull.Value ? null : values[i];
                }
                batch.Add(row);
                if (batch.Count >= batchSize)
                {
                    yield return batch;
                    batch = new List<object?[]>(batchSize);
                }
            }
            if (batch.Count > 0)
            {
                yield return batch;
            }
            await Task.CompletedTask;
        }
    }

    /// <summary>
    /// Maps a source column name to its ordinal and expected CLR type, validating presence and type.
    /// </summary>
    public sealed class TypedColumnMap
    {
        private readonly Dictionary<string, int> _ordinals;
        private readonly IDataReader _reader;

        /// <summary>Creates a column map over <paramref name="reader"/>.</summary>
        public TypedColumnMap(IDataReader reader)
        {
            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }
            _reader = reader;
            _ordinals = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < reader.FieldCount; i++)
            {
                string name = reader.GetName(i);
                if (!_ordinals.ContainsKey(name))
                {
                    _ordinals[name] = i;
                }
            }
        }

        /// <summary>The number of columns in the source reader.</summary>
        public int ColumnCount => _reader.FieldCount;

        /// <summary>Returns the ordinal for <paramref name="columnName"/>, or -1 when absent.</summary>
        public int GetOrdinal(string columnName)
        {
            if (string.IsNullOrWhiteSpace(columnName))
            {
                throw new ArgumentException("Column name must not be empty.", nameof(columnName));
            }
            if (_ordinals.TryGetValue(columnName, out int ordinal))
            {
                return ordinal;
            }
            return -1;
        }

        /// <summary>True when <paramref name="columnName"/> exists in the source.</summary>
        public bool HasColumn(string columnName) => GetOrdinal(columnName) >= 0;

        /// <summary>
        /// Reads a typed value from <paramref name="row"/> at <paramref name="columnName"/>, returning
        /// null when the cell is null or the column is absent.
        /// </summary>
        public T? GetValue<T>(object?[] row, string columnName)
        {
            int ordinal = GetOrdinal(columnName);
            if (ordinal < 0 || ordinal >= row.Length)
            {
                return default;
            }
            object? value = row[ordinal];
            if (value == null || value == DBNull.Value)
            {
                return default;
            }
            if (value is T typed)
            {
                return typed;
            }
            try
            {
                return (T)Convert.ChangeType(value, typeof(T), System.Globalization.CultureInfo.InvariantCulture);
            }
            catch (Exception ex)
            {
                LogMessage.Warning("ETL.TypedColumnMap.GetValue: column value could not be converted.", ex, ("column", columnName), ("targetType", typeof(T).Name), ("exceptionType", ex.GetType().Name));
                throw new InvalidCastException($"Column '{columnName}' value '{value}' cannot be converted to {typeof(T).Name}.", ex);
            }
        }
    }

    /// <summary>
    /// Outcome counts for a bounded bulk operation. Counts are exact where the driver reports them and
    /// are never invented when the driver only aggregates.
    /// </summary>
    public sealed record BulkOperationOutcome(
        long Accepted,
        long Rejected,
        long Unprocessed,
        long Unknown)
    {
        /// <summary>No rows processed.</summary>
        public static BulkOperationOutcome Empty { get; } = new BulkOperationOutcome(0, 0, 0, 0);

        /// <summary>Total rows accounted for (accepted + rejected + unprocessed + unknown).</summary>
        public long Total => Accepted + Rejected + Unprocessed + Unknown;
    }
}
