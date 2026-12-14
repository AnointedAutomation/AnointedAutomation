// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.GrantKit.Mapping;

namespace AnointedAutomation.GrantKit.Trimming
{
    /// <summary>
    /// The outcome of one trim: the text that fits, what was removed, the counts before and after and, when the text
    /// cannot be cut to the limit, one finding. A normal outcome is a result, never an exception.
    /// </summary>
    public sealed class TrimResult
    {
        /// <summary>Creates a trim result.</summary>
        /// <param name="Text">The text to use. Not null.</param>
        /// <param name="fits">True when the text fits the limit.</param>
        /// <param name="trimmed">True when <paramref name="Text"/> differs from the original.</param>
        /// <param name="originalCount">The count of the original text, 0 or more.</param>
        /// <param name="finalCount">The count of <paramref name="Text"/>, 0 or more.</param>
        /// <param name="RemovedSegments">The removed parts, in original order, as exact substrings of the input. Not null.</param>
        /// <param name="Finding">The <c>trim-impossible</c> finding, or null when the trim worked.</param>
        /// <exception cref="ArgumentNullException">The text or the removed segments are null.</exception>
        /// <exception cref="ArgumentException">A count is negative.</exception>
        public TrimResult(
            string Text,
            bool fits,
            bool trimmed,
            int originalCount,
            int finalCount,
            IReadOnlyList<string> RemovedSegments,
            MappingFinding? Finding)
        {
            if (Text == null)
            {
                throw new ArgumentNullException(nameof(Text));
            }
            if (RemovedSegments == null)
            {
                throw new ArgumentNullException(nameof(RemovedSegments));
            }
            if (originalCount < 0)
            {
                throw new ArgumentException("An original count cannot be negative, not " + originalCount + ".", nameof(originalCount));
            }
            if (finalCount < 0)
            {
                throw new ArgumentException("A final count cannot be negative, not " + finalCount + ".", nameof(finalCount));
            }
            this.Text = Text;
            this.fits = fits;
            this.trimmed = trimmed;
            this.originalCount = originalCount;
            this.finalCount = finalCount;
            this.RemovedSegments = RemovedSegments;
            this.Finding = Finding;
        }

        /// <summary>The text to use.</summary>
        public string Text { get; }

        /// <summary>True when the text fits the limit.</summary>
        public bool fits { get; }

        /// <summary>True when <see cref="Text"/> differs from the original.</summary>
        public bool trimmed { get; }

        /// <summary>The count of the original text, in the limit's unit.</summary>
        public int originalCount { get; }

        /// <summary>The count of <see cref="Text"/>, in the limit's unit.</summary>
        public int finalCount { get; }

        /// <summary>The removed parts, in original order, as exact substrings of the input.</summary>
        public IReadOnlyList<string> RemovedSegments { get; }

        /// <summary>The <c>trim-impossible</c> finding, or null when the trim worked.</summary>
        public MappingFinding? Finding { get; }
    }
}
