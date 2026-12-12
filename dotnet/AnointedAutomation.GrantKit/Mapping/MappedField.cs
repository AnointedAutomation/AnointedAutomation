// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.GrantKit.Templates;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// One field of a mapped report: where it sits, the text that goes in it and where that text came from. Immutable.
    /// <see cref="Text"/> is null when nothing filled the field, so a renderer can tell an empty field from a field
    /// whose text is empty.
    /// </summary>
    public sealed class MappedField
    {
        /// <summary>Creates one mapped field from a renderer's point of view.</summary>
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
            this.SectionId = null;
            this.Text = Text;
            this.SourcePath = null;
            this.AnswerId = AnswerId;
            this.answerVersion = answerVersion;
            this.count = null;
            this.Limit = null;
        }

        /// <summary>Creates one mapped field from a mapping run.</summary>
        /// <param name="fieldId">The template field id.</param>
        /// <param name="sectionId">The template section id the field sits in.</param>
        /// <param name="text">The text for the field, or null when nothing filled it.</param>
        /// <param name="sourcePath">The program-data path or bank tag the text came from, when known.</param>
        /// <param name="answerId">The bank answer id, when the bank filled the field.</param>
        /// <param name="answerVersion">The answer version, set exactly when <paramref name="answerId"/> is set.</param>
        /// <param name="count">How much the text holds in the limit unit, when the field has a limit.</param>
        /// <param name="limit">The field's limit, when it has one.</param>
        /// <exception cref="ArgumentNullException">The field id or the section id is null.</exception>
        internal MappedField(
            string fieldId,
            string sectionId,
            string? text,
            string? sourcePath,
            string? answerId,
            int? answerVersion,
            int? count,
            Limit? limit)
        {
            if (fieldId == null)
            {
                throw new ArgumentNullException(nameof(fieldId));
            }
            if (sectionId == null)
            {
                throw new ArgumentNullException(nameof(sectionId));
            }

            this.Id = fieldId;
            this.SectionId = sectionId;
            this.Text = text;
            this.SourcePath = sourcePath;
            this.AnswerId = answerId;
            this.answerVersion = answerVersion;
            this.count = count;
            this.Limit = limit;
        }

        /// <summary>The template field id.</summary>
        public string Id { get; }

        /// <summary>The template field id, the name the mapping tests and the report JSON use.</summary>
        public string FieldId { get { return Id; } }

        /// <summary>The template section id the field sits in, or null for a field built by a renderer.</summary>
        public string? SectionId { get; }

        /// <summary>The text for the field, or null when nothing filled it.</summary>
        public string? Text { get; }

        /// <summary>The program-data path or the bank tag the text came from, or null when nothing filled the field.</summary>
        public string? SourcePath { get; }

        /// <summary>The bank answer id that filled the field, or null when program data did.</summary>
        public string? AnswerId { get; }

        /// <summary>The version of the bank answer that filled the field, or null when program data did.</summary>
        public int? answerVersion { get; }

        /// <summary>How much <see cref="Text"/> holds in the field's limit unit, or null when the field has no limit.</summary>
        public int? count { get; }

        /// <summary>The field's limit, or null when it has none.</summary>
        public Limit? Limit { get; }
    }
}
