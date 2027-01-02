// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.Repository.Snowflake.Tests;


public class SnowflakeIdentifierTests
{
    [Fact]
    public void Qualified_JoinsQuotedParts()
    {
        Assert.Equal("\"DB\".\"SCH\".\"TBL\"", SnowflakeIdentifier.Qualified("DB", "SCH", "TBL"));
    }

    [Fact]
    public void Quote_RejectsEmbeddedQuote()
    {
        Assert.Throws<ArgumentException>(() => SnowflakeIdentifier.Quote("a\"b"));
    }

    [Fact]
    public void Quote_WrapsInDoubleQuotes()
    {
        Assert.Equal("\"FOO\"", SnowflakeIdentifier.Quote("FOO"));
    }
}

