// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Algorithms.Sequences
{

    /// <summary>
    /// One edit run in a Myers diff: an equal stretch, an inserted element, or a deleted element.
    /// </summary>
    public sealed class SequenceEdit
    {
        /// <summary>
        /// Creates one edit run.
        /// </summary>
        /// <param name="kind">Whether the run is equal, inserted or deleted.</param>
        /// <param name="beforeIndex">The index in the before list the run starts at.</param>
        /// <param name="afterIndex">The index in the after list the run starts at.</param>
        /// <param name="length">How many elements the run covers.</param>
        public SequenceEdit(SequenceEditKind kind, int beforeIndex, int afterIndex, int length)
        {
            Kind = kind;
            BeforeIndex = beforeIndex;
            AfterIndex = afterIndex;
            Length = length;
        }

        /// <summary>The index in the after list the run starts at.</summary>
        public int AfterIndex { get; }

        /// <summary>The index in the before list the run starts at.</summary>
        public int BeforeIndex { get; }

        /// <summary>Whether the run is equal, inserted or deleted.</summary>
        public SequenceEditKind Kind { get; }

        /// <summary>How many elements the run covers.</summary>
        public int Length { get; }
    }
}
