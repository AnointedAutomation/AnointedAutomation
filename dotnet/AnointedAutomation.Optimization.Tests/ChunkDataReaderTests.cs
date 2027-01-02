// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Copyright 2026 Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE).

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.Optimization;
using AnointedAutomation.ETL;
using Xunit;

namespace AnointedAutomation.Optimization.Tests
{
    public class ChunkDataReaderTests
    {

        [Fact]
        public void GetChars_CopiesAtOffsetAndStopsAtFieldEnd()
        {
            using ChunkDataReader reader = BuildReader();
            Assert.True(reader.Read());
            char[] buffer = new char[3];
            Assert.Equal(1L, reader.GetChars(1, 0, null, 0, 0));
            Assert.Equal(1L, reader.GetChars(1, 0, buffer, 1, 2));
            Assert.Equal('a', buffer[1]);
            Assert.Equal(0L, reader.GetChars(1, 1, buffer, 1, 1));
        }

        [Fact]
        public void GetOrdinal_IsCaseInsensitive()
        {
            ChunkDataReader reader = BuildReader();
            Assert.Equal(1, reader.GetOrdinal("NAME"));
            Assert.Equal(-1, reader.GetOrdinal("nope"));
        }

        [Fact]
        public void Indexers_AndValues()
        {
            ChunkDataReader reader = BuildReader();
            reader.Read();
            Assert.Equal(1, reader["id"]);
            Assert.Equal("a", reader[1]);
            object[] values = new object[reader.FieldCount];
            Assert.Equal(3, reader.GetValues(values));
        }

        [Fact]
        public void NullCell_ReadsAsDBNull_AndTypedGetterThrowsInvalidCast()
        {
            ChunkDataReader reader = BuildReader();
            reader.Read();
            reader.Read();
            Assert.Equal(DBNull.Value, reader.GetValue(1));
            object[] values = new object[reader.FieldCount];
            reader.GetValues(values);
            Assert.Equal(DBNull.Value, values[1]);
            InvalidCastException failure = Assert.Throws<InvalidCastException>(() => reader.GetString(1));
            Assert.Contains("name", failure.Message);
        }

        [Fact]
        public void Read_IteratesRows()
        {
            ChunkDataReader reader = BuildReader();
            Assert.Equal(3, reader.FieldCount);
            Assert.True(reader.Read());
            Assert.Equal(1, reader.GetInt32(0));
            Assert.Equal("a", reader.GetString(1));
            Assert.True(reader.GetBoolean(2));
            Assert.True(reader.Read());
            Assert.True(reader.IsDBNull(1));
            Assert.False(reader.Read());
        }

        [Fact]
        public void TypedGetter_WrongType_ThrowsInvalidCast()
        {
            ChunkDataReader reader = BuildReader();
            reader.Read();
            Assert.Throws<InvalidCastException>(() => reader.GetString(0));
        }
        private static ChunkDataReader BuildReader() => new ChunkDataReader(
            new[] { "id", "name", "flag" },
            new[] { typeof(int), typeof(string), typeof(bool) },
            new List<object?[]>
            {
                new object?[] { 1, "a", true },
                new object?[] { 2, null, false },
            });
    }
}
