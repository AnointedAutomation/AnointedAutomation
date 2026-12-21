// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.DocumentProcessing
{
    /// <summary>
    /// One section of a parsed document: a run of non-blank lines between blank lines, with its 0-based position.
    /// </summary>
    public sealed class DocumentSection
    {
        /// <summary>
        /// Creates a section with its position and lines.
        /// </summary>
        /// <param name="index">The 0-based position of the section in the document.</param>
        /// <param name="lines">The lines of the section in document order.</param>
        internal DocumentSection(int index, IReadOnlyList<DocumentLine> lines)
        {
            Index = index;
            Lines = lines;
        }

        /// <summary>
        /// The 0-based position of the section in the document.
        /// </summary>
        public int Index { get; }

        /// <summary>
        /// The lines of the section in document order, with their original line numbers.
        /// </summary>
        public IReadOnlyList<DocumentLine> Lines { get; }
    }
}
