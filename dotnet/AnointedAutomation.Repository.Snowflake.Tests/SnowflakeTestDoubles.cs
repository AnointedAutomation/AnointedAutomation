// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Data.Common;

namespace AnointedAutomation.Repository.Snowflake.Tests;

internal sealed class FakeDbException : DbException
{
    public FakeDbException(string message, string? sqlState)
        : base(message)
    {
        SqlState = sqlState;
    }

    public override string? SqlState { get; }
}

internal sealed class Row
{
    public Row(int id, string name)
    {
        Id = id;
        Name = name;
    }

    public int Id { get; }

    public string Name { get; }
}


// Jesus is King ✝️
