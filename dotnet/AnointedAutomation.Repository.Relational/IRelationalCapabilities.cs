// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.Repository.Relational;

/// <summary>
/// Declares which <see cref="RelationalCapability"/> flags a provider supports. Callers check
/// <see cref="Supports"/> before relying on a feature; providers must report their true
/// capabilities and never silently downgrade safety.
/// </summary>
public interface IRelationalCapabilities
{
    /// <summary>
    /// The set of capabilities this provider supports.
    /// </summary>
    IReadOnlyCollection<RelationalCapability> Capabilities { get; }

    /// <summary>
    /// Returns true when the provider supports the given capability.
    /// </summary>
    /// <param name="capability">The capability to check.</param>
    /// <returns>True when supported.</returns>
    bool Supports(RelationalCapability capability);
}