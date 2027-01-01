// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AnointedAutomation.Repository.Relational;

/// <summary>
/// A provider's declared support for each <see cref="RepositoryCapability"/>. Callers check
/// <see cref="Supports"/> before relying on a feature, and <see cref="Require"/> fails with
/// <see cref="UnsupportedRepositoryCapabilityException"/> when a capability is not supported.
/// </summary>
public sealed class ProviderCapabilityMatrix
{
    private readonly IReadOnlyDictionary<RepositoryCapability, CapabilityDeclaration> _declarations;

    /// <summary>
    /// Creates a matrix from the provider's declarations.
    /// </summary>
    /// <param name="providerName">The provider name shown in capability errors; required.</param>
    /// <param name="declarations">One declaration per capability; at least one, with no duplicate capability.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="providerName"/> is null or whitespace, or <paramref name="declarations"/> is empty or repeats a capability.</exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="declarations"/> or one of its entries is null.</exception>
    public ProviderCapabilityMatrix(string providerName, IEnumerable<CapabilityDeclaration> declarations)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerName);
        ArgumentNullException.ThrowIfNull(declarations);

        Dictionary<RepositoryCapability, CapabilityDeclaration> copy = new Dictionary<RepositoryCapability, CapabilityDeclaration>();
        foreach (CapabilityDeclaration declaration in declarations)
        {
            ArgumentNullException.ThrowIfNull(declaration);
            if (!copy.TryAdd(declaration.Capability, declaration))
            {
                throw new ArgumentException("Capability '" + declaration.Capability + "' is declared more than once.", nameof(declarations));
            }
        }

        if (copy.Count == 0)
        {
            throw new ArgumentException("At least one capability declaration is required.", nameof(declarations));
        }

        ProviderName = providerName;
        _declarations = new ReadOnlyDictionary<RepositoryCapability, CapabilityDeclaration>(copy);
    }

    /// <summary>Gets every declared capability and its declaration.</summary>
    public IReadOnlyDictionary<RepositoryCapability, CapabilityDeclaration> Declarations => _declarations;

    /// <summary>Gets the provider name shown in capability errors.</summary>
    public string ProviderName { get; }

    /// <summary>
    /// Returns the declaration for a capability.
    /// </summary>
    /// <param name="capability">The capability to look up; must be a known value other than <see cref="RepositoryCapability.Unknown"/>.</param>
    /// <returns>The declared capability.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="capability"/> is not a known declared value.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the provider declared no support level for the capability.</exception>
    public CapabilityDeclaration DeclarationFor(RepositoryCapability capability)
    {
        if (capability == RepositoryCapability.Unknown || !Enum.IsDefined(capability))
        {
            throw new ArgumentOutOfRangeException(nameof(capability), capability, "Unknown is not a declarable capability.");
        }

        if (!_declarations.TryGetValue(capability, out CapabilityDeclaration? declaration))
        {
            throw new InvalidOperationException("Provider '" + ProviderName + "' does not declare the '" + capability + "' capability.");
        }

        return declaration;
    }

    /// <summary>
    /// Throws <see cref="UnsupportedRepositoryCapabilityException"/> unless the provider supports a capability.
    /// </summary>
    /// <param name="capability">The required capability; must be a known value other than <see cref="RepositoryCapability.Unknown"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="capability"/> is not a known declared value.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the provider declared no support level for the capability.</exception>
    /// <exception cref="UnsupportedRepositoryCapabilityException">Thrown when the capability is unsupported.</exception>
    public void Require(RepositoryCapability capability)
    {
        CapabilityDeclaration declaration = DeclarationFor(capability);
        if (declaration.Support != RepositoryCapabilitySupport.Supported)
        {
            throw new UnsupportedRepositoryCapabilityException(ProviderName, capability, declaration.Reason);
        }
    }

    /// <summary>
    /// Returns true only when the provider declares the capability as supported.
    /// </summary>
    /// <param name="capability">The capability to check; must be a known value other than <see cref="RepositoryCapability.Unknown"/>.</param>
    /// <returns>True when the capability is supported.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="capability"/> is not a known declared value.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the provider declared no support level for the capability.</exception>
    public bool Supports(RepositoryCapability capability)
    {
        return DeclarationFor(capability).Support == RepositoryCapabilitySupport.Supported;
    }
}
