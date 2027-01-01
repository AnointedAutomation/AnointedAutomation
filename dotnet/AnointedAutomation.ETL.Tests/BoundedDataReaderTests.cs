// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    public class BoundedDataReaderTests
    {
        [Fact]
        public async Task ReadBatchesAsync_SplitsIntoBoundedBatches()
        {
            DataTable table = new DataTable();
            table.Columns.Add("id", typeof(int));
            table.Columns.Add("name", typeof(string));
            for (int i = 0; i < 5; i++)
            {
                table.Rows.Add(i, "n" + i.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            using DbDataReader reader = table.CreateDataReader();

            int batchCount = 0;
            int rowCount = 0;
            await foreach (IReadOnlyList<object?[]> batch in BoundedDataReader.ReadBatchesAsync(reader, 2))
            {
                batchCount++;
                Assert.True(batch.Count <= 2);
                rowCount += batch.Count;
            }
            Assert.Equal(3, batchCount);
            Assert.Equal(5, rowCount);
        }

        [Fact]
        public async Task ReadBatchesAsync_EmptyReader_YieldsNothing()
        {
            DataTable table = new DataTable();
            table.Columns.Add("id", typeof(int));
            using DbDataReader reader = table.CreateDataReader();

            int batchCount = 0;
            await foreach (IReadOnlyList<object?[]> batch in BoundedDataReader.ReadBatchesAsync(reader, 10))
            {
                batchCount++;
            }
            Assert.Equal(0, batchCount);
        }

        [Fact]
        public async Task ReadBatchesAsync_Cancellation_Throws()
        {
            DataTable table = new DataTable();
            table.Columns.Add("id", typeof(int));
            for (int i = 0; i < 100; i++)
            {
                table.Rows.Add(i);
            }
            using DbDataReader reader = table.CreateDataReader();
            using CancellationTokenSource cts = new CancellationTokenSource();

            int count = 0;
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            {
                await foreach (IReadOnlyList<object?[]> batch in BoundedDataReader.ReadBatchesAsync(reader, 1, cts.Token))
                {
                    count++;
                    if (count == 1)
                    {
                        await cts.CancelAsync();
                    }
                }
            });
        }

        [Fact]
        public void ReadBatchesAsync_NullReader_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => BoundedDataReader.ReadBatchesAsync(null!));
        }

        [Fact]
        public void ReadBatchesAsync_InvalidBatchSize_Throws()
        {
            DataTable table = new DataTable();
            table.Columns.Add("id", typeof(int));
            using DbDataReader reader = table.CreateDataReader();
            Assert.Throws<ArgumentOutOfRangeException>(() => BoundedDataReader.ReadBatchesAsync(reader, 0));
        }

        [Fact]
        public void TypedColumnMap_GetOrdinalAndValue()
        {
            DataTable table = new DataTable();
            table.Columns.Add("Id", typeof(int));
            table.Columns.Add("Name", typeof(string));
            table.Rows.Add(42, "hello");
            using IDataReader reader = table.CreateDataReader();
            reader.Read();
            object[] rowValues = new object[2];
            reader.GetValues(rowValues);
            object?[] row = new object?[2];
            for (int i = 0; i < 2; i++) row[i] = rowValues[i] == DBNull.Value ? null : rowValues[i];
            for (int i = 0; i < row.Length; i++)
            {
                if (row[i] == DBNull.Value) row[i] = null;
            }

            TypedColumnMap map = new TypedColumnMap(reader);
            Assert.Equal(0, map.GetOrdinal("Id"));
            Assert.Equal(1, map.GetOrdinal("NAME"));
            Assert.Equal(-1, map.GetOrdinal("Missing"));
            Assert.True(map.HasColumn("id"));
            Assert.False(map.HasColumn("nope"));
            Assert.Equal(42, map.GetValue<int>(row, "Id"));
            Assert.Equal("hello", map.GetValue<string>(row, "Name"));
        }

        [Fact]
        public void TypedColumnMap_GetValue_MissingColumn_Throws()
        {
            DataTable table = new DataTable();
            table.Columns.Add("Id", typeof(int));
            table.Rows.Add(42);
            using IDataReader reader = table.CreateDataReader();
            reader.Read();
            object?[] row = new object?[] { 42 };

            TypedColumnMap map = new TypedColumnMap(reader);
            KeyNotFoundException ex = Assert.Throws<KeyNotFoundException>(() => map.GetValue<string>(row, "Missing"));
            Assert.Contains("Missing", ex.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void TypedColumnMap_GetValue_InvalidConversion_ThrowsWithoutRawValue()
        {
            DataTable table = new DataTable();
            table.Columns.Add("Id", typeof(string));
            table.Rows.Add("sensitive-cell-value");
            using IDataReader reader = table.CreateDataReader();
            reader.Read();
            object?[] row = new object?[] { "sensitive-cell-value" };

            TypedColumnMap map = new TypedColumnMap(reader);
            InvalidCastException ex = Assert.Throws<InvalidCastException>(() => map.GetValue<int>(row, "Id"));
            Assert.Contains("Id", ex.Message, StringComparison.Ordinal);
            Assert.Contains("ordinal 0", ex.Message, StringComparison.Ordinal);
            Assert.Contains("Int32", ex.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("sensitive-cell-value", ex.Message, StringComparison.Ordinal);
            Assert.Null(ex.InnerException);
            Assert.DoesNotContain("sensitive-cell-value", ex.ToString(), StringComparison.Ordinal);
        }

        [Fact]
        public void TypedColumnMap_NullReader_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new TypedColumnMap(null!));
        }

        [Fact]
        public void BulkOperationOutcome_Total()
        {
            BulkOperationOutcome o = new BulkOperationOutcome(3, 1, 2, 4);
            Assert.Equal(10, o.Total);
            Assert.Equal(BulkOperationOutcome.Empty, new BulkOperationOutcome(0, 0, 0, 0));
        }
    }
}
