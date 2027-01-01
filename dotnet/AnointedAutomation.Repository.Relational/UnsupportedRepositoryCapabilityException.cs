// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Repository.Relational;

/// <summary>
/// Thrown when a caller requires a capability that the provider's <see cref="ProviderCapabilityMatrix"/>
/// declares as unsupported. The message carries the provider and capability, and the reason when
/// one was declared.
/// </summary>
public sealed class UnsupportedRepositoryCapabilityException : NotSupportedException
{
    /// <summary>
    /// Creates the exception for an unsupported capability.
    /// </summary>
    /// <param name="providerName">The provider that does not support the capability; required.</param>
    /// <param name="capability">The required capability; must be a known value other than <see cref="RepositoryCapability.Unknown"/>.</param>
    /// <param name="reason">The provider's stated reason, or null when none was recorded.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="providerName"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="capability"/> is not a known declared value.</exception>
    public UnsupportedRepositoryCapabilityException(string providerName, RepositoryCapability capability, string? reason)
        : base(BuildMessage(providerName, capability, reason))
    {
        ProviderName = providerName;
        Capability = capability;
        Reason = reason;
    }

    /// <summary>Gets the capability the provider does not support.</summary>
    public RepositoryCapability Capability { get; }

    /// <summary>Gets the provider that does not support the capability.</summary>
    public string ProviderName { get; }

    /// <summary>Gets the provider's stated reason, or null when none was recorded.</summary>
    public string? Reason { get; }

    private static string BuildMessage(string providerName, RepositoryCapability capability, string? reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerName);
        if (capability == RepositoryCapability.Unknown || !Enum.IsDefined(capability))
        {
            throw new ArgumentOutOfRangeException(nameof(capability), capability, "Unknown is not a declarable capability.");
        }

        string message = "Provider '" + providerName + "' does not support the '" + capability + "' capability.";
        if (!string.IsNullOrWhiteSpace(reason))
        {
            message = message + " Reason: " + reason;
        }

        return message;
    }
}
