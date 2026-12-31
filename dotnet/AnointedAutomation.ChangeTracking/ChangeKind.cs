// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.ChangeTracking
{
    /// <summary>
    /// The kind of a single tracked change: a value was added, removed or updated.
    /// </summary>
    public enum ChangeKind
    {
        /// <summary>No change kind is set.</summary>
        Unknown = 0,

        /// <summary>The value is present only in the later snapshot.</summary>
        Added,

        /// <summary>The value is present only in the earlier snapshot.</summary>
        Removed,

        /// <summary>The value is present in both snapshots but differs.</summary>
        Updated,
    }
}
