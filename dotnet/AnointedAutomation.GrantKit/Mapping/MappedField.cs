// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>One field of a mapped report: its id, its label, the text that goes in it and, when the answer bank
    /// filled it, the version of the answer that was used. Immutable.</summary>
    public sealed class MappedField
    {
        /// <summary>Creates a mapped field.</summary>
        /// <param name="id">The field id.</param>
        /// <param name="label">The field label.</param>
        /// <param name="text">The text for the field, trimmed to its limit; empty when nothing filled it.</param>
        /// <param name="answerVersion">The version of the answer that filled it, or null when program data did.</param>
        /// <exception cref="ArgumentNullException">The id, the label or the text is null.</exception>
        public MappedField(string id, string label, string text, int? answerVersion)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }
            if (label == null)
            {
                throw new ArgumentNullException(nameof(label));
            }
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }
            Id = id;
            Label = label;
            Text = text;
            this.answerVersion = answerVersion;
        }

        /// <summary>The field id.</summary>
        public string Id { get; }

        /// <summary>The field label.</summary>
        public string Label { get; }

        /// <summary>The text for the field, trimmed to its limit; empty when nothing filled it.</summary>
        public string Text { get; }

        /// <summary>The version of the answer that filled the field, or null when program data did.</summary>
        public int? answerVersion { get; }
    }
}
