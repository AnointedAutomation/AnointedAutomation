// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.GrantKit.Templates;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// One template field after a mapping run: the text to send to the funder, or null when nothing filled it, the
    /// section it belongs to, the bank answer or program data path it came from, and how much of the funder's limit
    /// the text uses.
    /// </summary>
    public sealed class MappedField
    {
        private const string MappedFieldPrefix = "Mapped field '";

        /// <summary>Creates one mapped field.</summary>
        /// <param name="FieldId">The template field id, matching <c>^[a-z0-9][a-z0-9-]{0,63}$</c>.</param>
        /// <param name="SectionId">The template section id, matching <c>^[a-z0-9][a-z0-9-]{0,63}$</c>.</param>
        /// <param name="Text">The text for the funder, or null when the field is missing.</param>
        /// <param name="SourcePath">The program data path the field was filled from, or null.</param>
        /// <param name="AnswerId">The bank answer id, only when the field is filled from the bank.</param>
        /// <param name="answerVersion">The answer version used; set exactly when <paramref name="AnswerId"/> is set.</param>
        /// <param name="count">The word or character count against the limit, or null when the field has no limit.</param>
        /// <param name="Limit">The funder's limit, or null when the field has none.</param>
        /// <exception cref="ArgumentException">
        /// An id is invalid, the text is blank, a count is negative, or the answer id and version do not match.
        /// </exception>
        public MappedField(
            string FieldId,
            string SectionId,
            string? Text,
            string? SourcePath,
            string? AnswerId,
            int? answerVersion,
            int? count,
            Limit? Limit)
        {
            if (FieldId == null)
            {
                throw new ArgumentNullException(nameof(FieldId));
            }
            if (!IdRules.IsValid(FieldId))
            {
                throw new ArgumentException(
                    "Mapped field id '" + FieldId + "' must match " + IdRules.DisplayPattern + ".");
            }
            if (SectionId == null)
            {
                throw new ArgumentNullException(nameof(SectionId));
            }
            if (!IdRules.IsValid(SectionId))
            {
                throw new ArgumentException(
                    "Mapped section id '" + SectionId + "' must match " + IdRules.DisplayPattern + ".",
                    nameof(SectionId));
            }
            if (Text != null && string.IsNullOrWhiteSpace(Text))
            {
                throw new ArgumentException(
                    MappedFieldPrefix + FieldId + "' must have text or null, not blank text.", nameof(Text));
            }
            if (SourcePath != null && string.IsNullOrWhiteSpace(SourcePath))
            {
                throw new ArgumentException(
                    MappedFieldPrefix + FieldId + "' must have a source path or null, not a blank one.",
                    nameof(SourcePath));
            }
            if (AnswerId != null && !IdRules.IsValid(AnswerId))
            {
                throw new ArgumentException(
                    "Answer id '" + AnswerId + "' must match " + IdRules.DisplayPattern + ".", nameof(AnswerId));
            }
            if (answerVersion != null && answerVersion.Value < 1)
            {
                throw new ArgumentException(
                    MappedFieldPrefix + FieldId + "' needs an answer version of 1 or more, not " + answerVersion.Value + ".",
                    nameof(answerVersion));
            }
            if (AnswerId == null && answerVersion != null)
            {
                throw new ArgumentException(
                    MappedFieldPrefix + FieldId + "' has an answer version without an answer id.", nameof(answerVersion));
            }
            if (AnswerId != null && answerVersion == null)
            {
                throw new ArgumentException(
                    MappedFieldPrefix + FieldId + "' has an answer id without an answer version.", nameof(answerVersion));
            }
            if (count != null && count.Value < 0)
            {
                throw new ArgumentException(
                    MappedFieldPrefix + FieldId + "' needs a count of 0 or more, not " + count.Value + ".",
                    nameof(count));
            }

            this.FieldId = FieldId;
            this.SectionId = SectionId;
            this.Text = Text;
            this.SourcePath = SourcePath;
            this.AnswerId = AnswerId;
            this.answerVersion = answerVersion;
            this.count = count;
            this.Limit = Limit;
        }

        /// <summary>The bank answer id, or null when the field is filled from the program data or missing.</summary>
        public string? AnswerId { get; }

        /// <summary>The answer version used, or null when no answer filled the field.</summary>
        public int? answerVersion { get; }

        /// <summary>The word or character count against the limit, or null when the field has no limit.</summary>
        public int? count { get; }

        /// <summary>The template field id.</summary>
        public string FieldId { get; }

        /// <summary>The funder's limit, or null when the field has none.</summary>
        public Limit? Limit { get; }

        /// <summary>The template section id.</summary>
        public string SectionId { get; }

        /// <summary>The program data path the field was filled from, or null.</summary>
        public string? SourcePath { get; }

        /// <summary>The text for the funder, or null when the field is missing.</summary>
        public string? Text { get; }
    }
}
