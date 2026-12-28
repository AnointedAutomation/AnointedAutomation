// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Diffing
{
    /// <summary>
    /// One line change in a text diff: an added or removed line with its position and text.
    /// </summary>
    public sealed class LineChange
    {
        /// <summary>
        /// Creates one line change.
        /// </summary>
        /// <param name="kind">Whether the line was added or removed.</param>
        /// <param name="beforeLine">The 1-based line number in the before text, or null for an added line.</param>
        /// <param name="afterLine">The 1-based line number in the after text, or null for a removed line.</param>
        /// <param name="text">The line text, without its line terminator.</param>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        public LineChange(ChangeKind kind, int? beforeLine, int? afterLine, string text)
        {
            Kind = kind;
            BeforeLine = beforeLine;
            AfterLine = afterLine;
            Text = text ?? throw new ArgumentNullException(nameof(text));
        }

        /// <summary>The 1-based line number in the after text, or null for a removed line.</summary>
        public int? AfterLine { get; }

        /// <summary>The 1-based line number in the before text, or null for an added line.</summary>
        public int? BeforeLine { get; }

        /// <summary>Whether the line was added or removed.</summary>
        public ChangeKind Kind { get; }

        /// <summary>The line text, without its line terminator.</summary>
        public string Text { get; }
    }
}
