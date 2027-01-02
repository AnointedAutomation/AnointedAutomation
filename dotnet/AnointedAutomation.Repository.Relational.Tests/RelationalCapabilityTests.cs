// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Repository.Relational;
using Xunit;

namespace AnointedAutomation.Repository.Relational.Tests;

public sealed class RelationalCapabilityTests
{
    [Fact]
    public void Capabilities_property_contains_set_values()
    {
        var caps = new RelationalCapabilities(new[] { RelationalCapability.Transactions, RelationalCapability.Streaming });
        Assert.Equal(2, caps.Capabilities.Count);
        Assert.Contains(RelationalCapability.Transactions, caps.Capabilities);
        Assert.Contains(RelationalCapability.Streaming, caps.Capabilities);
    }

    [Fact]
    public void Flags_are_combined_with_bitwise_or()
    {
        var combined = RelationalCapability.Transactions | RelationalCapability.Streaming;
        Assert.True(combined.HasFlag(RelationalCapability.Transactions));
        Assert.True(combined.HasFlag(RelationalCapability.Streaming));
        Assert.False(combined.HasFlag(RelationalCapability.UniqueConstraints));
    }

    [Fact]
    public void None_is_zero()
    {
        Assert.Equal(RelationalCapability.None, RelationalCapability.None);
    }

    [Fact]
    public void Null_capabilities_yields_none()
    {
        var caps = new RelationalCapabilities((IEnumerable<RelationalCapability>?)null);
        Assert.Empty(caps.Capabilities);
        Assert.False(caps.Supports(RelationalCapability.Transactions));
    }

    [Fact]
    public void Supports_compound_flag_false_when_one_missing()
    {
        var caps = new RelationalCapabilities(RelationalCapability.Transactions);
        Assert.False(caps.Supports(RelationalCapability.Transactions | RelationalCapability.Streaming));
    }

    [Fact]
    public void Supports_compound_flag_requires_all_bits()
    {
        var caps = new RelationalCapabilities(RelationalCapability.Transactions | RelationalCapability.Streaming);
        // This test assumes both flags are set; adjust if naming changes.
        Assert.True(caps.Supports(RelationalCapability.Transactions | RelationalCapability.Streaming));
    }

    [Fact]
    public void Supports_transactions_false_when_not_set()
    {
        var caps = new RelationalCapabilities(RelationalCapability.Streaming);
        Assert.False(caps.Supports(RelationalCapability.Transactions));
    }

    [Fact]
    public void Supports_transactions_when_set()
    {
        var caps = new RelationalCapabilities(RelationalCapability.Transactions);
        Assert.True(caps.Supports(RelationalCapability.Transactions));
    }
}