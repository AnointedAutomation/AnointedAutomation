// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// The kind of lease: a shared read or an exclusive write.
    /// </summary>
    public enum LeaseKind
    {
        /// <summary>No kind has been determined.</summary>
        Unknown = 0,

        /// <summary>A shared read lease.</summary>
        Read = 1,

        /// <summary>An exclusive write lease.</summary>
        Write = 2,
    }
}