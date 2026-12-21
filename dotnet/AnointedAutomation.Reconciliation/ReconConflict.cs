// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.Reconciliation
{
    /// <summary>
    /// One conflict: the records of a single bucket that reached the other side within no tolerance at all. Left and
    /// right could not be paired, so the difference between the two sides is reported instead of a match.
    /// </summary>
    public sealed class ReconConflict
    {
        /// <summary>
        /// Creates a conflict.
        /// </summary>
        /// <param name="leftIds">The unmatchable left ids of the bucket, sorted ordinally.</param>
        /// <param name="rightIds">The unmatchable right ids of the bucket, sorted ordinally.</param>
        /// <param name="smallestAbsoluteDifference">The smallest <c>|right - left|</c> across the two id lists.</param>
        internal ReconConflict(IReadOnlyList<string> leftIds, IReadOnlyList<string> rightIds, decimal smallestAbsoluteDifference)
        {
            LeftIds = leftIds;
            RightIds = rightIds;
            SmallestAbsoluteDifference = smallestAbsoluteDifference;
        }

        /// <summary>Gets the left ids that reached no right record within tolerance, sorted ordinally.</summary>
        public IReadOnlyList<string> LeftIds { get; }

        /// <summary>Gets the right ids that reached no left record within tolerance, sorted ordinally.</summary>
        public IReadOnlyList<string> RightIds { get; }

        /// <summary>Gets the smallest absolute difference between a left and a right amount of this conflict.</summary>
        public decimal SmallestAbsoluteDifference { get; }
    }
}
