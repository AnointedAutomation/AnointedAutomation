// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;

namespace AnointedAutomation.GrantKit.Bank
{
    /// <summary>
    /// One wording of an <see cref="Answer"/> at one version number, with who wrote it, when, how many words it holds
    /// and where it was used. A version is immutable, so a new wording is a new version and no earlier text is lost.
    /// </summary>
    public sealed class AnswerVersion
    {
        /// <summary>Creates a version.</summary>
        /// <param name="version">The version number of its answer, 1 or more.</param>
        /// <param name="text">The answer text. Not null, empty or whitespace.</param>
        /// <param name="authorLabel">Who wrote this wording, for example initials or a team name. Not blank.</param>
        /// <param name="createdDate">When the wording was created, read from the injected clock.</param>
        /// <param name="usedForNote">Where the wording was used, in free text, or null when it was not used yet.</param>
        /// <exception cref="ArgumentOutOfRangeException">The version number is below 1.</exception>
        /// <exception cref="ArgumentException">The text or the author label is null or blank, or the date has an
        /// offset.</exception>
        public AnswerVersion(int version, string text, string authorLabel, DateTimeOffset createdDate, string? usedForNote)
        {
            if (version < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(version),
                    "A version number starts at 1, not " + version.ToString(CultureInfo.InvariantCulture) + ".");
            }
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("A version needs text.", nameof(text));
            }
            if (string.IsNullOrWhiteSpace(authorLabel))
            {
                throw new ArgumentException("A version needs an author label.", nameof(authorLabel));
            }
            if (createdDate.Offset != TimeSpan.Zero)
            {
                throw new ArgumentException(
                    "An answer version date must use a zero offset, not "
                    + createdDate.Offset.ToString()
                    + ".",
                    nameof(createdDate));
            }
            this.version = version;
            Text = text;
            AuthorLabel = authorLabel;
            this.createdDate = createdDate;
            UsedForNote = usedForNote;
            wordCount = BankRules.CountWords(text);
        }

        /// <summary>The version number of its answer, starting at 1 and increasing by one.</summary>
        public int version { get; }

        /// <summary>The answer text of this version.</summary>
        public string Text { get; }

        /// <summary>Who wrote this wording.</summary>
        public string AuthorLabel { get; }

        /// <summary>When the wording was created, from the injected clock.</summary>
        public DateTimeOffset createdDate { get; }

        /// <summary>How many words the text holds, counted from the text.</summary>
        public int wordCount { get; }

        /// <summary>Where the wording was used, in free text, or null when it was not used yet.</summary>
        public string? UsedForNote { get; }
    }
}
