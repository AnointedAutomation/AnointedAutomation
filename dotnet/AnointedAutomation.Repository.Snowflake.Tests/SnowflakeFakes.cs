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

internal sealed class FakeCommandResult
{
    public FakeCommandResult(
        int rowsAffected = 0,
        object scalar = null,
        Exception error = null,
        string queryId = null,
        FakeDataReader reader = null)
    {
        RowsAffected = rowsAffected;
        Scalar = scalar;
        Error = error;
        QueryId = queryId;
        Reader = reader;
    }

    public Exception Error { get; }

    public string QueryId { get; }

    public FakeDataReader Reader { get; }

    public int RowsAffected { get; }

    public object Scalar { get; }
}

internal sealed class FakeConnection : DbConnection
{
    private readonly List<FakeCommand> commands = new List<FakeCommand>();

    public FakeConnection(
        string account,
        string database,
        string schema,
        string role,
        string warehouse)
    {
        Account = account;
        Database = database;
        Schema = schema;
        Role = role;
        Warehouse = warehouse;
    }

    public string Account { get; }

    public IReadOnlyList<FakeCommand> Commands => commands;

    public override string ConnectionString { get; set; } = string.Empty;

    public override string Database { get; }

    public override string DataSource => "fake";

    public Func<FakeCommand, FakeCommandResult> Handler { get; set; }

    public string Role { get; }

    public string Schema { get; }

    public override string ServerVersion => "1.0";

    public override ConnectionState State => ConnectionState.Open;

    public string Warehouse { get; }

    public override void ChangeDatabase(string databaseName)
    {
    }

    public override void Close()
    {
    }

    public override void Open()
    {
    }

    public override Task OpenAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel)
    {
        throw new NotSupportedException();
    }

    protected override DbCommand CreateDbCommand()
    {
        var command = new FakeCommand(this);
        commands.Add(command);
        return command;
    }
}

internal sealed class FakeCommand : DbCommand
{
    private readonly FakeConnection connection;
    private DbTransaction transaction;

    public FakeCommand(FakeConnection connection)
    {
        this.connection = connection;
    }

    public override string CommandText { get; set; } = string.Empty;

    public override int CommandTimeout { get; set; } = 30;

    public override CommandType CommandType { get; set; } = CommandType.Text;

    public override bool DesignTimeVisible { get; set; }

    public string QueryId { get; set; }

    public FakeCommandResult Result { get; set; } = new FakeCommandResult();

    public override UpdateRowSource UpdatedRowSource { get; set; }

    protected override DbConnection DbConnection
    {
        get => connection;
        set => throw new InvalidOperationException("The fake command is bound to its connection.");
    }

    protected override DbParameterCollection DbParameterCollection { get; } = new FakeParameterCollection();

    protected override DbTransaction DbTransaction
    {
        get => transaction ?? throw new InvalidOperationException("The fake command has no transaction.");
        set => transaction = value;
    }

    public override void Cancel()
    {
    }

    public override int ExecuteNonQuery()
    {
        return ExecuteCoreWithErrors().RowsAffected;
    }

    public override Task<int> ExecuteNonQueryAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(ExecuteCoreWithErrors().RowsAffected);
    }

    public override object ExecuteScalar()
    {
        return ExecuteCoreWithErrors().Scalar;
    }

    public override Task<object> ExecuteScalarAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(ExecuteCoreWithErrors().Scalar);
    }

    public override void Prepare()
    {
    }

    protected override DbParameter CreateDbParameter()
    {
        return new FakeParameter();
    }

    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
    {
        FakeCommandResult result = ExecuteCore();
        if (result.Reader != null)
        {
            return result.Reader;
        }

        if (result.Scalar != null)
        {
            return new FakeDataReader(new[] { new object[] { result.Scalar } });
        }

        return new FakeDataReader(Array.Empty<object[]>());
    }

    private FakeCommandResult ExecuteCore()
    {
        if (connection.Handler != null)
        {
            FakeCommandResult result = connection.Handler(this);
            if (result.QueryId != null)
            {
                QueryId = result.QueryId;
            }

            return result;
        }

        return Result;
    }

    private FakeCommandResult ExecuteCoreWithErrors()
    {
        FakeCommandResult result = ExecuteCore();
        if (result.Error != null)
        {
            throw result.Error;
        }

        return result;
    }
}

internal sealed class FakeParameter : DbParameter
{
    private object value = DBNull.Value;

    public override DbType DbType { get; set; }

    public override ParameterDirection Direction { get; set; } = ParameterDirection.Input;

    public override bool IsNullable { get; set; }

    public override string ParameterName { get; set; } = string.Empty;

    public override byte Precision { get; set; }

    public override byte Scale { get; set; }

    public override int Size { get; set; }

    public override string SourceColumn { get; set; } = string.Empty;

    public override bool SourceColumnNullMapping { get; set; }

    public string TypeName { get; set; }

    public override object Value
    {
        get => value;
        set
        {
            if (value == null || value is DBNull)
            {
                this.value = DBNull.Value;
            }
            else
            {
                this.value = value;
            }
        }
    }

    public override void ResetDbType()
    {
    }
}

internal sealed class FakeParameterCollection : DbParameterCollection
{
    private readonly List<DbParameter> parameters = new List<DbParameter>();

    public override int Count => parameters.Count;

    public override object SyncRoot => parameters;

    public override int Add(object value)
    {
        parameters.Add((DbParameter)value);
        return parameters.Count - 1;
    }

    public override void AddRange(Array values)
    {
        foreach (object item in values)
        {
            Add(item);
        }
    }

    public override void Clear()
    {
        parameters.Clear();
    }

    public override bool Contains(object value)
    {
        return value is DbParameter parameter && parameters.Contains(parameter);
    }

    public override bool Contains(string value)
    {
        return parameters.Any(parameter => string.Equals(parameter.ParameterName, value, StringComparison.Ordinal));
    }

    public override void CopyTo(Array array, int index)
    {
        foreach (DbParameter parameter in parameters)
        {
            array.SetValue(parameter, index++);
        }
    }

    public override IEnumerator GetEnumerator()
    {
        return parameters.GetEnumerator();
    }

    public override int IndexOf(object value)
    {
        return parameters.IndexOf((DbParameter)value);
    }

    public override int IndexOf(string parameterName)
    {
        for (int index = 0; index < parameters.Count; index++)
        {
            if (string.Equals(parameters[index].ParameterName, parameterName, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }

    public override void Insert(int index, object value)
    {
        parameters.Insert(index, (DbParameter)value);
    }

    public override void Remove(object value)
    {
        parameters.Remove((DbParameter)value);
    }

    public override void RemoveAt(int index)
    {
        parameters.RemoveAt(index);
    }

    public override void RemoveAt(string parameterName)
    {
        int index = IndexOf(parameterName);
        if (index >= 0)
        {
            parameters.RemoveAt(index);
        }
    }

    protected override DbParameter GetParameter(int index)
    {
        return parameters[index];
    }

    protected override DbParameter GetParameter(string parameterName)
    {
        foreach (DbParameter parameter in parameters)
        {
            if (string.Equals(parameter.ParameterName, parameterName, StringComparison.Ordinal))
            {
                return parameter;
            }
        }

        throw new ArgumentException("No parameter named " + parameterName, nameof(parameterName));
    }

    protected override void SetParameter(int index, DbParameter value)
    {
        parameters[index] = value;
    }

    protected override void SetParameter(string parameterName, DbParameter value)
    {
        int index = IndexOf(parameterName);
        if (index < 0)
        {
            throw new ArgumentException("No parameter named " + parameterName, nameof(parameterName));
        }

        parameters[index] = value;
    }
}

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