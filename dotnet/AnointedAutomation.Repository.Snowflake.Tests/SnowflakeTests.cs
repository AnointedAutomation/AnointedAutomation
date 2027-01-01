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

public class SnowflakeMergeDuplicateGuardTests
{
    [Fact]
    public void AllowsUniqueKeysAcrossBatches()
    {
        IReadOnlyList<IReadOnlyList<string>> batches = new List<IReadOnlyList<string>>
        {
            new List<string> { "a", "b" },
            new List<string> { "c" }
        };
        Assert.False(SnowflakeMergeDuplicateGuard.HasDuplicateSourceKeys(batches, r => r));
    }

    [Fact]
    public void AllowsUniqueSourceKeys()
    {
        string[] rows = new[] { "a", "b" };
        Assert.False(SnowflakeMergeDuplicateGuard.HasDuplicateSourceKeys(rows, r => r));
        SnowflakeMergeDuplicateGuard.RejectDuplicateSourceKeys(rows, r => r);
    }

    [Fact]
    public void RejectsDuplicateSourceKeys()
    {
        string[] rows = new[] { "a", "a" };
        Assert.Throws<InvalidOperationException>(() =>
            SnowflakeMergeDuplicateGuard.RejectDuplicateSourceKeys(rows, r => r));
    }

    [Fact]
    public void RejectsDuplicateSourceKeysAcrossBatches()
    {
        IReadOnlyList<IReadOnlyList<string>> batches = new List<IReadOnlyList<string>>
        {
            new List<string> { "a", "b" },
            new List<string> { "b", "c" }
        };
        Assert.True(SnowflakeMergeDuplicateGuard.HasDuplicateSourceKeys(batches, r => r));
        Assert.Throws<InvalidOperationException>(() =>
            SnowflakeMergeDuplicateGuard.RejectDuplicateSourceKeys(batches, r => r));
    }

    [Fact]
    public void StandardTable_DoesNotSupportTryInsert()
    {
        SnowflakeTableCapabilities standard = new SnowflakeTableCapabilities(SnowflakeTableKind.Standard);
        Assert.False(standard.TryInsertSupported);
        Assert.False(standard.EnforcedUniqueConstraints);
        Assert.Equal(SnowflakeTableKind.Standard, standard.Kind);
        Assert.True(standard.IsKnown);

        SnowflakeTableCapabilities unknown = new SnowflakeTableCapabilities(SnowflakeTableKind.Unknown);
        Assert.Equal(SnowflakeTableKind.Unknown, unknown.Kind);
        Assert.False(unknown.IsKnown);
        Assert.False(unknown.TryInsertSupported);
        Assert.False(unknown.EnforcedUniqueConstraints);
    }
}

// Jesus is King ✝️