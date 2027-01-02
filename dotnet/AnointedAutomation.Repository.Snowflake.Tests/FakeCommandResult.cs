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

