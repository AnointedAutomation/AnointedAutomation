// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Threading;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{
    /// <summary>
    /// Reads a <see cref="DbDataReader"/> in bounded batches without materializing the whole result set.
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
            DbDataReader reader,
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
            DbDataReader reader,
            int batchSize,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            int fieldCount = reader.FieldCount;
            List<object?[]> batch = new List<object?[]>(batchSize);
            while (await reader.ReadAsync(cancellationToken))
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
        }
    }
}
