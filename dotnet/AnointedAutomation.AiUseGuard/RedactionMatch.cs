// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// One value a detector found in a prompt: where it starts and how long it is, which detector found it and what
    /// category it belongs to. A match is a typed result, never an exception; an invalid span is a detector bug and is
    /// rejected with an <see cref="ArgumentException"/>.
    /// </summary>
    public sealed class RedactionMatch
    {
        /// <summary>Creates a match.</summary>
        /// <param name="detectorId">The stable id of the detector, for example <c>email</c>. Not null or blank.</param>
        /// <param name="category">The category of the value. <see cref="RedactionCategory.None"/> is rejected.</param>
        /// <param name="start">The 0-based offset of the value in the prompt. Not negative.</param>
        /// <param name="length">The length of the value in characters. At least 1.</param>
        /// <param name="value">
        /// The detected text, exactly as it appears in the prompt. Not null or blank, and its length must equal
        /// <paramref name="length"/>. Never write this value to a log, an audit record or an exception.
        /// </param>
        /// <exception cref="ArgumentException">
        /// The detector id or the value is blank, the category is <see cref="RedactionCategory.None"/>, the start is
        /// negative, the length is below 1, or the value length differs from the length.
        /// </exception>
        public RedactionMatch(string detectorId, RedactionCategory category, int start, int length, string value)
        {
            if (string.IsNullOrWhiteSpace(detectorId))
            {
                throw new ArgumentException("A match needs the id of the detector that found it.", nameof(detectorId));
            }
            if (category == RedactionCategory.None)
            {
                throw new ArgumentException("A match needs a category.", nameof(category));
            }
            if (start < 0)
            {
                throw new ArgumentException("A match start is 0-based.", nameof(start));
            }
            if (length < 1)
            {
                throw new ArgumentException("A match covers at least one character.", nameof(length));
            }
            if (string.IsNullOrEmpty(value))
            {
                throw new ArgumentException("A match needs the detected value.", nameof(value));
            }
            if (value.Length != length)
            {
                throw new ArgumentException("A match value must be as long as the length it reports.", nameof(value));
            }

            DetectorId = detectorId;
            this.category = category;
            this.start = start;
            this.length = length;
            Value = value;
        }

        /// <summary>The stable id of the detector that found the value.</summary>
        public string DetectorId { get; }

        /// <summary>The category of the value.</summary>
        public RedactionCategory category { get; }

        /// <summary>The 0-based offset of the value in the prompt.</summary>
        public int start { get; }

        /// <summary>The length of the value in characters.</summary>
        public int length { get; }

        /// <summary>The detected text itself. Never write it to a log, an audit record or an exception.</summary>
        public string Value { get; }
    }
}
