// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Repository.Relational;

/// <summary>
/// How a provider meets one <see cref="RepositoryCapability"/> in its conformance matrix.
/// </summary>
public enum RepositoryCapabilitySupport
{
    /// <summary>The support level was not determined and cannot be declared.</summary>
    Unknown = 0,

    /// <summary>The provider meets the full capability contract.</summary>
    Supported = 1,

    /// <summary>The provider does not meet the capability contract; a reason is required.</summary>
    Unsupported = 2,
}
