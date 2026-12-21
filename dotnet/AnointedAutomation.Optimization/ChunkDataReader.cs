// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Copyright 2024 Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE).
// Originally created by Alexander Fields. Ported and modernized for the AnointedAutomation monorepo.

using System;
using System.Collections.Generic;
using System.Data;

namespace AnointedAutomation.Optimization
{
    /// <summary>
    /// An in-memory <see cref="IDataReader"/> over a set of rows, useful for feeding batched data
    /// into APIs that expect a data reader (for example bulk-copy or CSV export helpers).
    /// </summary>
    public class ChunkDataReader : IDataReader
    {
        private readonly string[] _columnNames;
        private readonly Type[] _columnTypes;
        private readonly List<object?[]> _rows;

        private int _currentRowIndex = -1;

        /// <summary>Creates a reader over the supplied column metadata and rows.</summary>
        public ChunkDataReader(string[] columnNames, Type[] columnTypes, List<object?[]> rows)
        {
            _columnNames = columnNames;
            _columnTypes = columnTypes;
            _rows = rows;
        }

        /// <inheritdoc />
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int Depth => 0;

        /// <inheritdoc />
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int FieldCount => _columnNames.Length;

        /// <inheritdoc />
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool IsClosed => false;

        /// <inheritdoc />
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int RecordsAffected => -1;

        /// <inheritdoc />
        public object this[int i] => GetValue(i);

        /// <inheritdoc />
        public object this[string name] => GetValue(GetOrdinal(name));

        /// <inheritdoc />
        public void Close()
        {
            // No unmanaged resources to release.
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <inheritdoc />
        public bool GetBoolean(int i) => GetTyped<bool>(i);

        /// <inheritdoc />
        public byte GetByte(int i) => GetTyped<byte>(i);

        /// <summary>
        /// Reads a stream of bytes from the specified column offset into the buffer. When
        /// <paramref name="buffer"/> is null the total length of the field in bytes is returned.
        /// </summary>
        public long GetBytes(int i, long fieldOffset, byte[]? buffer, int bufferoffset, int length)
        {
            object? columnValue = _rows[_currentRowIndex][i];
            if (columnValue == null || columnValue == DBNull.Value)
            {
                return 0;
            }

            if (columnValue is not byte[] data)
            {
                throw new InvalidCastException($"Column {i} does not contain a byte[].");
            }

            if (buffer == null)
            {
                return data.Length;
            }

            if (fieldOffset >= data.Length)
            {
                return 0;
            }

            int available = data.Length - (int)fieldOffset;
            if (length > available)
            {
                length = available;
            }

            Array.Copy(data, (int)fieldOffset, buffer, bufferoffset, length);
            return length;
        }

        /// <inheritdoc />
        public char GetChar(int i) => GetTyped<char>(i);

        /// <summary>
        /// Reads a stream of characters from the specified column offset into the buffer. When
        /// <paramref name="buffer"/> is null the total length of the field in chars is returned.
        /// </summary>
        public long GetChars(int i, long fieldoffset, char[]? buffer, int bufferoffset, int length)
        {
            object? columnValue = _rows[_currentRowIndex][i];
            if (columnValue == null || columnValue == DBNull.Value)
            {
                return 0;
            }

            if (columnValue is not string data)
            {
                throw new InvalidCastException($"Column {i} does not contain a string.");
            }

            if (buffer == null)
            {
                return data.Length;
            }

            if (fieldoffset >= data.Length)
            {
                return 0;
            }

            int available = data.Length - (int)fieldoffset;
            if (length > available)
            {
                length = available;
            }

            data.CopyTo((int)fieldoffset, buffer, bufferoffset, length);
            return length;
        }

        /// <inheritdoc />
        public IDataReader GetData(int i) => throw new NotImplementedException();

        /// <inheritdoc />
        public string GetDataTypeName(int i) => _columnTypes[i].Name;

        /// <inheritdoc />
        public DateTime GetDateTime(int i) => GetTyped<DateTime>(i);

        /// <inheritdoc />
        public decimal GetDecimal(int i) => GetTyped<decimal>(i);

        /// <inheritdoc />
        public double GetDouble(int i) => GetTyped<double>(i);

        /// <inheritdoc />
        public Type GetFieldType(int i) => _columnTypes[i];

        /// <inheritdoc />
        public float GetFloat(int i) => GetTyped<float>(i);

        /// <inheritdoc />
        public Guid GetGuid(int i) => GetTyped<Guid>(i);

        /// <inheritdoc />
        public short GetInt16(int i) => GetTyped<short>(i);

        /// <inheritdoc />
        public int GetInt32(int i) => GetTyped<int>(i);

        /// <inheritdoc />
        public long GetInt64(int i) => GetTyped<long>(i);

        /// <inheritdoc />
        public string GetName(int i) => _columnNames[i];

        /// <inheritdoc />
        public int GetOrdinal(string name)
        {
            for (int index = 0; index < _columnNames.Length; index++)
            {
                if (_columnNames[index].Equals(name, StringComparison.OrdinalIgnoreCase))
                {
                    return index;
                }
            }
            return -1;
        }

        /// <inheritdoc />
        public DataTable? GetSchemaTable() => null;

        /// <inheritdoc />
        public string GetString(int i) => GetTyped<string>(i);

        /// <summary>Returns the cell value; a null cell is reported as <see cref="DBNull.Value"/> per the <see cref="IDataRecord"/> contract.</summary>
        public object GetValue(int i)
        {
            object? value = _rows[_currentRowIndex][i];
            if (value == null)
            {
                return DBNull.Value;
            }
            return value;
        }

        /// <inheritdoc />
        public int GetValues(object[] values)
        {
            for (int index = 0; index < FieldCount; index++)
            {
                values[index] = GetValue(index);
            }
            return FieldCount;
        }

        /// <inheritdoc />
        public bool IsDBNull(int i)
        {
            object? value = _rows[_currentRowIndex][i];
            return value == null || value == DBNull.Value;
        }

        /// <inheritdoc />
        public bool NextResult() => false;

        /// <summary>Advances to the next row; returns false when there are no more rows.</summary>
        public bool Read()
        {
            _currentRowIndex++;
            return _currentRowIndex < _rows.Count;
        }

        /// <summary>Closes managed resources when explicitly disposed.</summary>
        /// <param name="disposing">True for explicit disposal.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                Close();
            }
        }

        /// <summary>
        /// Returns the cell as <typeparamref name="T"/>. A null or <see cref="DBNull"/> cell throws
        /// <see cref="InvalidCastException"/> like every ADO.NET typed getter; check <see cref="IsDBNull"/> first.
        /// </summary>
        private T GetTyped<T>(int i)
        {
            object value = GetValue(i);
            if (value == DBNull.Value)
            {
                throw new InvalidCastException($"Column {i} ({_columnNames[i]}) is null and cannot be read as {typeof(T).Name}.");
            }
            return (T)value;
        }
    }
}
