// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.GrantKit.Trimming
{
    /// <summary>
    /// The text a limit left, what it removed, and whether it fitted at all. Immutable. When
    /// <see cref="fits"/> is false the text is the original and <see cref="Finding"/> says why it cannot be cut.
    /// </summary>
    public sealed class TrimResult
    {
        private readonly List<string> _removedSegments;

        internal TrimResult(
            string text,
            bool fits,
            bool trimmed,
            int originalCount,
            int finalCount,
            List<string> removedSegments,
            Mapping.MappingFinding? finding)
        {
            Text = text;
            this.fits = fits;
            this.trimmed = trimmed;
            this.originalCount = originalCount;
            this.finalCount = finalCount;
            _removedSegments = removedSegments;
            Finding = finding;
        }

        /// <summary>The text that fits the limit, or the original text when it cannot be cut.</summary>
        public string Text { get; }

        /// <summary>True when the text fits the limit; false when even the first sentence is too long.</summary>
        public bool fits { get; }

        /// <summary>True when the text was cut.</summary>
        public bool trimmed { get; }

        /// <summary>How much the original text held, in the limit's unit.</summary>
        public int originalCount { get; }

        /// <summary>How much <see cref="Text"/> holds, in the limit's unit.</summary>
        public int finalCount { get; }

        /// <summary>The exact substrings the cut removed, in the order they appeared.</summary>
        public IReadOnlyList<string> RemovedSegments { get { return _removedSegments.AsReadOnly(); } }

        /// <summary>Why the text cannot be cut, or null when it fits or was cut.</summary>
        public Mapping.MappingFinding? Finding { get; }
    }
}
