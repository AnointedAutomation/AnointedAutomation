// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// One template field after a mapping run: the text to send to the funder, or null when nothing filled it, and
    /// the bank answer it came from. A field filled from the program data has no answer id.
    /// </summary>
    public sealed class MappedField
    {
        /// <summary>Creates one mapped field.</summary>
        /// <param name="Id">The template field id, matching <c>^[a-z0-9][a-z0-9-]{0,63}$</c>.</param>
        /// <param name="Text">The text for the funder, or null when the field is missing.</param>
        /// <param name="AnswerId">The bank answer id, only when the field is filled from the bank.</param>
        /// <param name="answerVersion">The answer version used; set exactly when <paramref name="AnswerId"/> is set.</param>
        /// <exception cref="ArgumentException">An id is invalid, the text is blank, or the answer id and version do not match.</exception>
        public MappedField(string Id, string? Text, string? AnswerId, int? answerVersion)
        {
            if (Id == null)
            {
                throw new ArgumentNullException(nameof(Id));
            }
            if (!IdRules.IsValid(Id))
            {
                throw new ArgumentException(
                    "Mapped field id '" + Id + "' must match " + IdRules.DisplayPattern + ".");
            }
            if (Text != null && string.IsNullOrWhiteSpace(Text))
            {
                throw new ArgumentException(
                    "Mapped field '" + Id + "' must have text or null, not blank text.", nameof(Text));
            }
            if (AnswerId != null && !IdRules.IsValid(AnswerId))
            {
                throw new ArgumentException(
                    "Answer id '" + AnswerId + "' must match " + IdRules.DisplayPattern + ".", nameof(AnswerId));
            }
            if (answerVersion != null && answerVersion.Value < 1)
            {
                throw new ArgumentException(
                    "Mapped field '" + Id + "' needs an answer version of 1 or more, not " + answerVersion.Value + ".",
                    nameof(answerVersion));
            }
            if (AnswerId == null && answerVersion != null)
            {
                throw new ArgumentException(
                    "Mapped field '" + Id + "' has an answer version without an answer id.", nameof(answerVersion));
            }
            if (AnswerId != null && answerVersion == null)
            {
                throw new ArgumentException(
                    "Mapped field '" + Id + "' has an answer id without an answer version.", nameof(answerVersion));
            }

            this.Id = Id;
            this.Text = Text;
            this.AnswerId = AnswerId;
            this.answerVersion = answerVersion;
        }

        /// <summary>The template field id.</summary>
        public string Id { get; }

        /// <summary>The text for the funder, or null when the field is missing.</summary>
        public string? Text { get; }

        /// <summary>The bank answer id, or null when the field is filled from the program data or missing.</summary>
        public string? AnswerId { get; }

        /// <summary>The answer version used, or null when no answer filled the field.</summary>
        public int? answerVersion { get; }
    }
}
