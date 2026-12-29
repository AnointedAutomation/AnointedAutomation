// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Repository.Relational;

/// <summary>
/// A simple set-based implementation of <see cref="IRelationalCapabilities"/>. Providers
/// construct one with their supported capability set.
/// </summary>
public sealed class RelationalCapabilities : IRelationalCapabilities
{
    private readonly HashSet<RelationalCapability> _capabilities;

    /// <summary>
    /// Creates a capabilities object from the given set. A null set yields no capabilities.
    /// </summary>
    /// <param name="capabilities">The supported capabilities.</param>
    public RelationalCapabilities(IEnumerable<RelationalCapability>? capabilities)
    {
        _capabilities = capabilities == null
            ? new HashSet<RelationalCapability>()
            : new HashSet<RelationalCapability>(capabilities);
    }

    /// <summary>
    /// Creates a capabilities object from a flags value.
    /// </summary>
    /// <param name="flags">The combined capability flags.</param>
    public RelationalCapabilities(RelationalCapability flags)
    {
        _capabilities = new HashSet<RelationalCapability>();
        foreach (RelationalCapability value in Enum.GetValues<RelationalCapability>())
        {
            if (value != RelationalCapability.None && flags.HasFlag(value))
            {
                _capabilities.Add(value);
            }
        }
    }

    /// <inheritdoc />
    public IReadOnlyCollection<RelationalCapability> Capabilities => _capabilities;

    /// <inheritdoc />
    public bool Supports(RelationalCapability capability)
    {
        if (capability == RelationalCapability.None)
        {
            return true;
        }

        // A compound flag is supported only when every constituent is supported.
        foreach (RelationalCapability value in Enum.GetValues<RelationalCapability>())
        {
            if (value != RelationalCapability.None && capability.HasFlag(value) && !_capabilities.Contains(value))
            {
                return false;
            }
        }

        return true;
    }
}