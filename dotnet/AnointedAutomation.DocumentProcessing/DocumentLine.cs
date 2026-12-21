// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DocumentProcessing
{
    /// <summary>
    /// One line of a parsed document: its 1-based line number in the original text and its text without the line break.
    /// </summary>
    public sealed class DocumentLine
    {
        /// <summary>
        /// Creates a line with its original line number and text.
        /// </summary>
        /// <param name="lineNumber">The 1-based line number in the original text.</param>
        /// <param name="text">The line text without the line break.</param>
        internal DocumentLine(int lineNumber, string text)
        {
            LineNumber = lineNumber;
            Text = text;
        }

        /// <summary>
        /// The 1-based line number in the original text.
        /// </summary>
        public int LineNumber { get; }

        /// <summary>
        /// The line text without the line break that ended it.
        /// </summary>
        public string Text { get; }
    }
}
