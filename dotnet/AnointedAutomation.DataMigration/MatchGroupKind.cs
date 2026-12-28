// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DataMigration
{
    /// <summary>The kind of a match group.</summary>
    public enum MatchGroupKind
    {
        /// <summary>The kind was not specified.</summary>
        Unknown = 0,
        /// <summary>An exact identifier match; accepted unless the policy is Manual.</summary>
        Exact = 1,
        /// <summary>A fuzzy match above the threshold with a clear winner.</summary>
        Fuzzy = 2,
        /// <summary>The top candidates are within the ambiguity margin and need review.</summary>
        Ambiguous = 3,
        /// <summary>Compared candidates that did not reach the threshold.</summary>
        Rejected = 4,
        /// <summary>A record with no match candidate.</summary>
        Unmatched = 5,
        /// <summary>An accepted group whose survivor must be chosen by a reviewer.</summary>
        Manual = 6,
        /// <summary>A block that hit a configured candidate or comparison bound and needs review.</summary>
        Incomplete = 7,
    }
}
