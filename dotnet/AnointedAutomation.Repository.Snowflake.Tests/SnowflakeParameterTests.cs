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


public class SnowflakeParameterTests
{
    [Fact]
    public void ApplyTo_SetsNameTypeAndMetadata()
    {
        SnowflakeParameter parameter = SnowflakeParameter.FromValue(
            "@p",
            123.45m,
            precision: 10,
            scale: 2);
        FakeParameter target = new FakeParameter();
        parameter.ApplyTo(target);
        Assert.Equal("@p", target.ParameterName);
        Assert.Equal(DbType.Decimal, target.DbType);
        Assert.Equal(123.45m, target.Value);
        Assert.Equal(10, target.Precision);
        Assert.Equal(2, target.Scale);
    }

    [Fact]
    public void FromValue_InfersTypesAndDecimalPrecision()
    {
        SnowflakeParameter integer = SnowflakeParameter.FromValue("@p", 123L);
        Assert.Equal(SnowflakeType.Int64, integer.Type);
        Assert.Equal(DbType.Int64, integer.DbType);

        SnowflakeParameter decimalParameter = SnowflakeParameter.FromValue("@p", 123.45m);
        Assert.Equal(SnowflakeType.Decimal, decimalParameter.Type);
        Assert.Equal<byte?>(5, decimalParameter.Precision);
        Assert.Equal<byte?>(2, decimalParameter.Scale);
    }

    [Fact]
    public void FromValue_NullRequiresExplicitType()
    {
        Assert.Throws<ArgumentException>(() => SnowflakeParameter.FromValue("@p", null));
        SnowflakeParameter parameter = SnowflakeParameter.FromValue("@p", null, SnowflakeType.Text);
        Assert.Null(parameter.Value);
        Assert.Equal(DbType.String, parameter.DbType);
    }

    [Fact]
    public void FromValue_RejectsIncompatibleType()
    {
        Assert.Throws<InvalidCastException>(() => SnowflakeParameter.FromValue("@p", 1L, SnowflakeType.Text));
        Assert.Throws<NotSupportedException>(() => SnowflakeParameter.FromValue("@p", new object()));
    }
    [Fact]
    public void FromValue_UsesExplicitVariantTypeName()
    {
        SnowflakeParameter parameter = SnowflakeParameter.FromValue("@p", "{\"a\":1}", SnowflakeType.Variant);
        Assert.Equal(SnowflakeType.Variant, parameter.Type);
        Assert.Equal("VARIANT", parameter.TypeName);
        Assert.Equal(DbType.Object, parameter.DbType);
    }


}

