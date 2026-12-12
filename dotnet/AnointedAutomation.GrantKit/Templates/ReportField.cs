// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Mapping;

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>
    /// One field of a funder report template: its id, its section, its label, where its text comes from, how that text
    /// is changed and how long it may be. A field takes its text from exactly one source: a program-data
    /// <see cref="SourcePath"/>, whose values a <see cref="Transform"/> may change, or a <see cref="BankTag"/>, which
    /// fills the field with an answer that carries the tag. The type is immutable, and it refuses an unknown transform
    /// or a broken path at the moment it is made, so a bad template never reaches the mapper.
    /// </summary>
    public sealed class ReportField
    {
        /// <summary>Creates a field.</summary>
        /// <param name="sectionId">The id of the section the field sits in. Not blank.</param>
        /// <param name="id">The field's id, unique in its template. Not blank.</param>
        /// <param name="label">The field's label, as the funder form writes it. Not blank.</param>
        /// <param name="source">The program-data path the text comes from, or null when the bank fills the field.</param>
        /// <param name="bankTag">The topic tag the text comes from, or null when program data fills the field.</param>
        /// <param name="transform">The transform as a template writes it, for example <c>sum</c> or <c>currency:USD</c>,
        /// or null for none.</param>
        /// <param name="required">True when the report is incomplete without this field.</param>
        /// <param name="limit">The most the field takes, or null for no limit.</param>
        /// <exception cref="ArgumentException">A name is blank, both sources or neither are given, the path or the
        /// transform is not valid, or a transform is given on a bank field.</exception>
        /// <exception cref="ArgumentNullException">The section id, the id or the label is null.</exception>
        public ReportField(
            string sectionId,
            string id,
            string label,
            string? source,
            string? bankTag,
            string? transform,
            bool required,
            Limit? limit)
        {
            if (sectionId == null)
            {
                throw new ArgumentNullException(nameof(sectionId));
            }
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }
            if (label == null)
            {
                throw new ArgumentNullException(nameof(label));
            }
            if (string.IsNullOrWhiteSpace(sectionId))
            {
                throw new ArgumentException("A report field sits in a section, and the section id is blank.", nameof(sectionId));
            }
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A report field needs an id.", nameof(id));
            }
            if (string.IsNullOrWhiteSpace(label))
            {
                throw new ArgumentException("A report field needs a label.", nameof(label));
            }
            if (source != null && string.IsNullOrWhiteSpace(source))
            {
                throw new ArgumentException("A field source is either null or a path, not blank.", nameof(source));
            }
            if (bankTag != null && string.IsNullOrWhiteSpace(bankTag))
            {
                throw new ArgumentException("A bank tag is either null or a tag, not blank.", nameof(bankTag));
            }
            bool hasSource = source != null;
            bool hasTag = bankTag != null;
            if (hasSource && hasTag)
            {
                throw new ArgumentException(
                    "A field takes its text from one source: a path or a bank tag, not both.",
                    nameof(bankTag));
            }
            if (!hasSource && !hasTag)
            {
                throw new ArgumentException("A field takes its text from a path or a bank tag.", nameof(source));
            }
            if (transform != null && string.IsNullOrWhiteSpace(transform))
            {
                throw new ArgumentException("A transform is either null or a transform, not blank.", nameof(transform));
            }
            if (!hasSource && transform != null)
            {
                throw new ArgumentException(
                    "A transform reads program data, so it needs a source path, not a bank tag.",
                    nameof(transform));
            }
            SectionId = sectionId;
            Id = id;
            Label = label;
            SourcePath = source;
            this.required = required;
            Limit = limit;
            if (bankTag != null)
            {
                BankTag = BankRules.NormalizeTag(bankTag);
            }
            if (source != null)
            {
                ParsedPath = DataPath.Parse(source);
            }
            if (transform != null)
            {
                Transform = transform;
                ParsedTransform = TransformRegistry.Parse(transform);
            }
        }

        /// <summary>The id of the section the field sits in.</summary>
        public string SectionId { get; }

        /// <summary>The field's id, unique in its template.</summary>
        public string Id { get; }

        /// <summary>The field's label, as the funder form writes it.</summary>
        public string Label { get; }

        /// <summary>The program-data path the text comes from, or null when the bank fills the field.</summary>
        public string? SourcePath { get; }

        /// <summary>The topic tag the text comes from, trimmed and lower-case, or null when program data fills the field.</summary>
        public string? BankTag { get; }

        /// <summary>The transform as the template writes it, or null for none.</summary>
        public string? Transform { get; }

        /// <summary>True when the report is incomplete without this field.</summary>
        public bool required { get; }

        /// <summary>The most the field takes, or null for no limit.</summary>
        public Limit? Limit { get; }

        /// <summary>The source path as parsed at load, or null when the bank fills the field.</summary>
        internal DataPath? ParsedPath { get; }

        /// <summary>The transform as parsed at load, or null for none.</summary>
        internal TransformSpec? ParsedTransform { get; }
    }
}
