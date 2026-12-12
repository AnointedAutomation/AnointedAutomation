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
            FieldId = fieldId;
            SectionId = sectionId;
            Text = text;
            SourcePath = sourcePath;
            AnswerId = answerId;
            this.answerVersion = answerVersion;
            this.count = count;
            Limit = limit;
        }

        /// <summary>The template field id.</summary>
        public string FieldId { get; }

        /// <summary>The template section id the field sits in.</summary>
        public string SectionId { get; }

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
