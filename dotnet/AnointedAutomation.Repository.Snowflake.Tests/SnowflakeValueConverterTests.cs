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


public class SnowflakeValueConverterTests
{
    [Fact]
    public void Convert_ConvertsTextAndTemporalValues()
    {
        Assert.Equal(42, SnowflakeValueConverter.Convert<int>("42"));
        Assert.Equal(Guid.Parse("11111111-1111-1111-1111-111111111111"), SnowflakeValueConverter.Convert<Guid>("11111111-1111-1111-1111-111111111111"));
        DateTimeOffset offset = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
        Assert.Equal(offset.DateTime, SnowflakeValueConverter.Convert<DateTime>(offset));
        Assert.Equal(offset, SnowflakeValueConverter.Convert<DateTimeOffset>(offset.DateTime));
    }

    [Fact]
    public void Convert_HandlesNullAndNullableTargets()
    {
        Assert.Null(SnowflakeValueConverter.Convert<int?>(null));
        Assert.Null(SnowflakeValueConverter.Convert<string>(DBNull.Value));
        Assert.Throws<InvalidOperationException>(() => SnowflakeValueConverter.Convert<int>(null));
    }
}

