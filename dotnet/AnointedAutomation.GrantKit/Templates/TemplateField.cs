// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>
    /// One field of a funder report template. It is filled from exactly one place: a path in the program data, or a
    /// topic tag in the answer bank.
    /// </summary>
    public sealed class TemplateField
    {
        /// <summary>Creates a template field.</summary>
        /// <param name="Id">The stable field id, matching <c>^[a-z0-9][a-z0-9-]{0,63}$</c>.</param>
        /// <param name="Label">The funder's label. Not blank.</param>
        /// <param name="type">What the field holds. <see cref="FieldType.None"/> is rejected.</param>
        /// <param name="required">True when the funder requires the field.</param>
        /// <param name="SourcePath">The program data path, or null when the field is filled from the bank.</param>
        /// <param name="BankTag">The answer bank tag, or null when the field is filled from the program data.</param>
        /// <param name="Transform">How to rewrite the source value, only with <paramref name="SourcePath"/>.</param>
        /// <param name="Limit">The funder's limit, when there is one.</param>
        /// <exception cref="ArgumentException">An id, label or value rule is broken, or both and neither source are set.</exception>
        public TemplateField(
            string Id,
            string Label,
            FieldType type,
            bool required,
            string? SourcePath,
            string? BankTag,
            string? Transform,
            Limit? Limit)
        {
            if (Id == null)
            {
                throw new ArgumentNullException(nameof(Id));
            }
            if (!IdRules.IsValid(Id))
            {
                throw new ArgumentException(
                    "Template field id '" + Id + "' must match " + IdRules.Pattern + ".",
                    nameof(Id));
            }
            if (string.IsNullOrWhiteSpace(Label))
            {
                throw new ArgumentException("A template field needs a label.", nameof(Label));
            }
            if (type == FieldType.None)
            {
                throw new ArgumentException("A template field needs a type other than None.", nameof(type));
            }

            bool hasSource = SourcePath != null;
            bool hasTag = BankTag != null;
            if (hasSource && string.IsNullOrWhiteSpace(SourcePath))
            {
                throw new ArgumentException("A template field source path must not be blank.", nameof(SourcePath));
            }
            if (hasTag && string.IsNullOrWhiteSpace(BankTag))
            {
                throw new ArgumentException("A template field bank tag must not be blank.", nameof(BankTag));
            }
            if (hasSource == hasTag)
            {
                throw new ArgumentException(
                    "A template field needs exactly one of SourcePath or BankTag, not both and not neither.",
                    nameof(SourcePath));
            }
            if (Transform != null && !hasSource)
            {
                throw new ArgumentException("A transform needs a source path.", nameof(Transform));
            }

            this.Id = Id;
            this.Label = Label;
            this.type = type;
            this.required = required;
            this.SourcePath = SourcePath;
            this.BankTag = BankTag;
            this.Transform = Transform;
            this.Limit = Limit;
        }

        /// <summary>The stable field id.</summary>
        public string Id { get; }

        /// <summary>The funder's label.</summary>
        public string Label { get; }

        /// <summary>What the field holds.</summary>
        public FieldType type { get; }

        /// <summary>True when the funder requires the field.</summary>
        public bool required { get; }

        /// <summary>The program data path, or null.</summary>
        public string? SourcePath { get; }

        /// <summary>The answer bank tag, or null.</summary>
        public string? BankTag { get; }

        /// <summary>How to rewrite the source value, or null.</summary>
        public string? Transform { get; }

        /// <summary>The funder's limit, or null.</summary>
        public Limit? Limit { get; }
    }
}
