// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

#nullable disable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Snowflake.Tests;


internal sealed class FakeDataReader : DbDataReader
{
    private int rowIndex = -1;

    public FakeDataReader(object[][] rows)
    {
        this.rows = Normalize(rows);
    }

    public override int Depth => 0;

    public override int FieldCount => rows.Length == 0 ? 0 : rows[0].Length;

    public override bool HasRows => rows.Length > 0;

    public override bool IsClosed => false;

    public override int RecordsAffected => -1;

    public override object this[int ordinal] => GetValue(ordinal);

    public override object this[string name] => GetValue(GetOrdinal(name));

    private object[][] rows { get; }

    public override bool GetBoolean(int ordinal)
    {
        return Convert.ToBoolean(GetValue(ordinal), CultureInfo.InvariantCulture);
    }

    public override byte GetByte(int ordinal)
    {
        return Convert.ToByte(GetValue(ordinal), CultureInfo.InvariantCulture);
    }

    public override long GetBytes(int ordinal, long dataOffset, byte[] buffer, int bufferOffset, int length)
    {
        byte[] value = (byte[])GetValue(ordinal);
        if (buffer == null)
        {
            throw new ArgumentNullException(nameof(buffer));
        }

        Array.Copy(value, (int)dataOffset, buffer, bufferOffset, length);
        return length;
    }

    public override char GetChar(int ordinal)
    {
        return Convert.ToChar(GetValue(ordinal), CultureInfo.InvariantCulture);
    }

    public override long GetChars(int ordinal, long dataOffset, char[] buffer, int bufferOffset, int length)
    {
        char[] value = (char[])GetValue(ordinal);
        if (buffer == null)
        {
            throw new ArgumentNullException(nameof(buffer));
        }

        Array.Copy(value, (int)dataOffset, buffer, bufferOffset, length);
        return length;
    }

    public override string GetDataTypeName(int ordinal)
    {
        return GetValue(ordinal).GetType().Name;
    }

    public override DateTime GetDateTime(int ordinal)
    {
        return Convert.ToDateTime(GetValue(ordinal), CultureInfo.InvariantCulture);
    }

    public override decimal GetDecimal(int ordinal)
    {
        return Convert.ToDecimal(GetValue(ordinal), CultureInfo.InvariantCulture);
    }

    public override double GetDouble(int ordinal)
    {
        return Convert.ToDouble(GetValue(ordinal), CultureInfo.InvariantCulture);
    }

    public override IEnumerator GetEnumerator()
    {
        foreach (object[] row in rows)
        {
            foreach (object value in row)
            {
                yield return value;
            }
        }
    }

    public override Type GetFieldType(int ordinal)
    {
        return GetValue(ordinal).GetType();
    }

    public override float GetFloat(int ordinal)
    {
        return Convert.ToSingle(GetValue(ordinal), CultureInfo.InvariantCulture);
    }

    public override Guid GetGuid(int ordinal)
    {
        return (Guid)GetValue(ordinal);
    }

    public override short GetInt16(int ordinal)
    {
        return Convert.ToInt16(GetValue(ordinal), CultureInfo.InvariantCulture);
    }

    public override int GetInt32(int ordinal)
    {
        return Convert.ToInt32(GetValue(ordinal), CultureInfo.InvariantCulture);
    }

    public override long GetInt64(int ordinal)
    {
        return Convert.ToInt64(GetValue(ordinal), CultureInfo.InvariantCulture);
    }

    public override string GetName(int ordinal)
    {
        throw new NotSupportedException();
    }

    public override int GetOrdinal(string name)
    {
        throw new NotSupportedException();
    }

    public override string GetString(int ordinal)
    {
        object value = GetValue(ordinal);
        if (value is DBNull)
        {
            throw new InvalidOperationException("The fake reader contains a null string.");
        }

        return (string)value;
    }

    public override object GetValue(int ordinal)
    {
        if (rowIndex < 0 || rowIndex >= rows.Length)
        {
            return DBNull.Value;
        }

        return rows[rowIndex][ordinal];
    }

    public override int GetValues(object[] values)
    {
        int count = Math.Min(values.Length, FieldCount);
        for (int index = 0; index < count; index++)
        {
            values[index] = GetValue(index);
        }

        return count;
    }

    public override bool IsDBNull(int ordinal)
    {
        return GetValue(ordinal) is DBNull;
    }

    public override bool NextResult()
    {
        return false;
    }

    public override Task<bool> NextResultAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(false);
    }

    public override bool Read()
    {
        if (rowIndex + 1 < rows.Length)
        {
            rowIndex++;
            return true;
        }

        return false;
    }

    public override Task<bool> ReadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Read());
    }

    private static object[][] Normalize(object[][] rows)
    {
        object[][] normalized = new object[rows.Length][];
        for (int rowIndex = 0; rowIndex < rows.Length; rowIndex++)
        {
            object[] source = rows[rowIndex];
            object[] target = new object[source.Length];
            for (int columnIndex = 0; columnIndex < source.Length; columnIndex++)
            {
                target[columnIndex] = NormalizeValue(source[columnIndex]);
            }

            normalized[rowIndex] = target;
        }

        return normalized;
    }

    private static object NormalizeValue(object value)
    {
        if (value == null)
        {
            return DBNull.Value;
        }

        return value;
    }
}
