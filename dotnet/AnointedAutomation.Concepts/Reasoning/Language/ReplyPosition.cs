// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;

namespace AnointedAutomation.Concepts.Reasoning.Language
{
    /// <summary>
    /// A line and byte position in a malformed reply, kept as numbers so no reply text enters a log.
    /// </summary>
    public readonly struct ReplyPosition : IEquatable<ReplyPosition>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ReplyPosition"/> struct.
        /// </summary>
        /// <param name="line">The zero-based line number.</param>
        /// <param name="bytePosition">The zero-based byte position in the line.</param>
        public ReplyPosition(long line, long bytePosition)
        {
            Line = line;
            BytePosition = bytePosition;
        }

        /// <summary>The zero-based byte position in the line.</summary>
        public long BytePosition { get; }

        /// <summary>The zero-based line number.</summary>
        public long Line { get; }

        /// <summary>Value equality.</summary>
        /// <param name="other">The other position.</param>
        /// <returns>True when both numbers match.</returns>
        public bool Equals(ReplyPosition other) =>
            Line == other.Line && BytePosition == other.BytePosition;

        /// <summary>Value equality.</summary>
        /// <param name="obj">The other object.</param>
        /// <returns>True when it is an equal position.</returns>
        public override bool Equals(object? obj)
        {
            ReplyPosition? other = obj as ReplyPosition?;
            return other.HasValue && Equals(other.Value);
        }

        /// <summary>Hash code over both numbers.</summary>
        /// <returns>The hash code.</returns>
        public override int GetHashCode() => HashCode.Combine(Line, BytePosition);
    }
}
