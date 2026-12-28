// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Diffing
{
    /// <summary>
    /// The kind of a single change: a value was added, removed or changed.
    /// </summary>
    public enum ChangeKind
    {
        /// <summary>No change kind is set.</summary>
        None = 0,

        /// <summary>The value is present only in the after object.</summary>
        Added,

        /// <summary>The value is present only in the before object.</summary>
        Removed,

        /// <summary>The value is present in both but differs.</summary>
        Changed,
    }
}
