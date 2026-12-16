// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.Reconciliation
{
    /// <summary>
    /// One ambiguous set: a connected group of records of a single bucket that holds more than one possible pair.
    /// Nothing in the set is assigned, so no record of it is ever counted as matched.
    /// </summary>
    public sealed class AmbiguousSet
    {
        /// <summary>
        /// Creates an ambiguous set.
        /// </summary>
        /// <param name="leftIds">The left ids of the set, sorted ordinally.</param>
        /// <param name="rightIds">The right ids of the set, sorted ordinally.</param>
        internal AmbiguousSet(IReadOnlyList<string> leftIds, IReadOnlyList<string> rightIds)
        {
            LeftIds = leftIds;
            RightIds = rightIds;
        }

        /// <summary>Gets the left ids that could each pair with more than one right, sorted ordinally.</summary>
        public IReadOnlyList<string> LeftIds { get; }

        /// <summary>Gets the right ids of the set, sorted ordinally.</summary>
        public IReadOnlyList<string> RightIds { get; }
    }
}
