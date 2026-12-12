// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.GrantKit.Trimming;

namespace AnointedAutomation.GrantKit.Bank
{
    /// <summary>
    /// One immutable version of an answer, with who wrote it and when. A new edit adds a version; it never changes an
    /// existing one.
    /// </summary>
    public sealed class AnswerVersion
    {
        /// <summary>Creates one answer version.</summary>
        /// <param name="version">The version number, 1 or more.</param>
        /// <param name="Text">The answer text. Not blank.</param>
        /// <param name="AuthorLabel">Who wrote this version. Not blank.</param>
        /// <param name="createdAt">When the version was written. Its offset must be zero.</param>
        /// <param name="UsedForNote">What this version was used for, when known.</param>
        /// <exception cref="ArgumentException">The version is below 1, a text is blank, or the date has an offset.</exception>
        public AnswerVersion(int version, string Text, string AuthorLabel, DateTimeOffset createdAt, string? UsedForNote)
        {
            if (version < 1)
            {
                throw new ArgumentException("An answer version must be 1 or more, not " + version + ".", nameof(version));
            }
            if (string.IsNullOrWhiteSpace(Text))
            {
                throw new ArgumentException("An answer version needs text.", nameof(Text));
            }
            if (string.IsNullOrWhiteSpace(AuthorLabel))
            {
                throw new ArgumentException("An answer version needs an author label.", nameof(AuthorLabel));
            }
            if (createdAt.Offset != TimeSpan.Zero)
            {
                throw new ArgumentException(
                    "An answer version date must use a zero offset, not " + createdAt.Offset.ToString() + ".",
                    nameof(createdAt));
            }
            this.version = version;
            this.Text = Text;
            this.AuthorLabel = AuthorLabel;
            this.createdAt = createdAt;
            this.UsedForNote = UsedForNote;
            wordCount = WordCounter.Count(Text, WordCounting.Whitespace);
        }

        /// <summary>The version number, 1 or more.</summary>
        public int version { get; }

        /// <summary>The answer text.</summary>
        public string Text { get; }

        /// <summary>Who wrote this version.</summary>
        public string AuthorLabel { get; }

        /// <summary>When the version was written, in UTC.</summary>
        public DateTimeOffset createdAt { get; }

        /// <summary>What this version was used for, when known.</summary>
        public string? UsedForNote { get; }

        /// <summary>The whitespace word count of <see cref="Text"/>.</summary>
        public int wordCount { get; }
    }
}
