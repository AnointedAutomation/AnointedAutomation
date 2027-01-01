// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Repository.Relational;

/// <summary>
/// One provider's declaration for one <see cref="RepositoryCapability"/>. An unsupported
/// declaration must state why, so a missing feature is reported explicitly and never dropped
/// silently.
/// </summary>
public sealed class CapabilityDeclaration
{
    /// <summary>
    /// Creates a declaration for a capability.
    /// </summary>
    /// <param name="capability">The capability being declared; must be a known value other than <see cref="RepositoryCapability.Unknown"/>.</param>
    /// <param name="support">The support level; must be <see cref="RepositoryCapabilitySupport.Supported"/> or <see cref="RepositoryCapabilitySupport.Unsupported"/>.</param>
    /// <param name="reason">Why the capability is unsupported; required when <paramref name="support"/> is <see cref="RepositoryCapabilitySupport.Unsupported"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="capability"/> or <paramref name="support"/> is not a known declared value.</exception>
    /// <exception cref="ArgumentException">Thrown when an unsupported declaration has no reason.</exception>
    public CapabilityDeclaration(RepositoryCapability capability, RepositoryCapabilitySupport support, string? reason = null)
    {
        if (capability == RepositoryCapability.Unknown || !Enum.IsDefined(capability))
        {
            throw new ArgumentOutOfRangeException(nameof(capability), capability, "Unknown is not a declarable capability.");
        }

        if (support == RepositoryCapabilitySupport.Unknown || !Enum.IsDefined(support))
        {
            throw new ArgumentOutOfRangeException(nameof(support), support, "Unknown is not a declarable support level.");
        }

        if (support == RepositoryCapabilitySupport.Unsupported && string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("An unsupported declaration must state a reason.", nameof(reason));
        }

        Capability = capability;
        Support = support;
        Reason = reason;
    }

    /// <summary>Gets the capability being declared.</summary>
    public RepositoryCapability Capability { get; }

    /// <summary>Gets the stated reason; required when <see cref="Support"/> is unsupported.</summary>
    public string? Reason { get; }

    /// <summary>Gets the support level.</summary>
    public RepositoryCapabilitySupport Support { get; }
}
