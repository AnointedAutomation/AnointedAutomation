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

