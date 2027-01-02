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

