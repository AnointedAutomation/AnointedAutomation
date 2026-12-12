// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// One record of a redaction: when it happened, which detector found the value, the category, the span in the
    /// original text and a salted hash of the value. It holds no raw value, so an audit log can be stored and shared
    /// without repeating the personal data it proves was removed.
    /// </summary>
    public sealed class RedactionAuditEntry
    {
        /// <summary>Creates an audit entry.</summary>
        /// <param name="occurredAt">When the redaction happened, from the injected clock.</param>
        /// <param name="detectorId">The detector that found the value. Not null or blank.</param>
        /// <param name="category">The category of the value. <see cref="RedactionCategory.None"/> is rejected.</param>
        /// <param name="start">The 0-based offset in the original prompt. Not negative.</param>
        /// <param name="length">The length of the value. At least 1.</param>
        /// <param name="valueHash">The salted hash of the value, lower-case hex. Not null or blank.</param>
        /// <exception cref="ArgumentException">
        /// The detector id or the hash is blank, the category is <see cref="RedactionCategory.None"/>, the start is
        /// negative, or the length is below 1.
        /// </exception>
        public RedactionAuditEntry(
            DateTimeOffset occurredAt,
            string detectorId,
            RedactionCategory category,
            int start,
            int length,
            string valueHash)
        {
            if (string.IsNullOrWhiteSpace(detectorId))
            {
                throw new ArgumentException("An audit entry needs the detector id.", nameof(detectorId));
            }
            if (category == RedactionCategory.None)
            {
                throw new ArgumentException("An audit entry needs a category.", nameof(category));
            }
            if (start < 0)
            {
                throw new ArgumentException("An audit entry start is 0-based.", nameof(start));
            }
            if (length < 1)
            {
                throw new ArgumentException("An audit entry covers at least one character.", nameof(length));
            }
            if (string.IsNullOrWhiteSpace(valueHash))
            {
                throw new ArgumentException("An audit entry needs the hash of the value.", nameof(valueHash));
            }

            this.occurredAt = occurredAt;
            DetectorId = detectorId;
            this.category = category;
            this.start = start;
            this.length = length;
            ValueHash = valueHash;
        }

        /// <summary>When the redaction happened.</summary>
        public DateTimeOffset occurredAt { get; }

        /// <summary>The detector that found the value.</summary>
        public string DetectorId { get; }

        /// <summary>The category of the value.</summary>
        public RedactionCategory category { get; }

        /// <summary>The 0-based offset in the original prompt.</summary>
        public int start { get; }

        /// <summary>The length of the value.</summary>
        public int length { get; }

        /// <summary>The salted hash of the value, lower-case hex.</summary>
        public string ValueHash { get; }
    }
}
