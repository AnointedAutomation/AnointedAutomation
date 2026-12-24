// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Enums
{
    /// <summary>
    /// Defines the direction in which records are sorted for keyset (cursor) pagination.
    /// </summary>
    public enum SortDirection
    {
        /// <summary>
        /// No sort direction has been determined; not a valid page or cursor direction.
        /// </summary>
        None = 0,
        /// <summary>
        /// Records are sorted from lowest to highest sort key.
        /// </summary>
        Ascending = 1,
        /// <summary>
        /// Records are sorted from highest to lowest sort key.
        /// </summary>
        Descending = 2
    }
}
