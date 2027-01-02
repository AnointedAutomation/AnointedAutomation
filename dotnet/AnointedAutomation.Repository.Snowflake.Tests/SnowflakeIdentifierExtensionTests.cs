// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Repository.Snowflake.Tests;


public class SnowflakeIdentifierExtensionTests
{
    [Fact]
    public void Literal_EscapesEmbeddedSingleQuotes()
    {
        Assert.Equal("'a''b'", SnowflakeIdentifier.Literal("a'b"));
    }

    [Fact]
    public void QuoteQualified_AcceptsOneToThreeParts()
    {
        Assert.Equal("\"DB\".\"SCH\".\"TBL\"", SnowflakeIdentifier.QuoteQualified("DB.SCH.TBL"));
        Assert.Equal("\"TBL\"", SnowflakeIdentifier.QuoteQualified("TBL"));
    }

    [Fact]
    public void QuoteQualified_RejectsFourParts()
    {
        Assert.Throws<ArgumentException>(() => SnowflakeIdentifier.QuoteQualified("A.B.C.D"));
    }
}

