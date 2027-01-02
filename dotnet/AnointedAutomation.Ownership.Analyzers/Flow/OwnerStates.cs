// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// The state flags of an owned resource in the flow analysis.
    /// </summary>
    [Flags]
    internal enum OwnerStates
    {
        /// <summary>No state has been determined.</summary>
        None = 0,

        /// <summary>The resource is live and can be used.</summary>
        Live = 1,

        /// <summary>The resource has been moved to a successor.</summary>
        Moved = 2,

        /// <summary>The resource has been released.</summary>
        Released = 4,
    }
}