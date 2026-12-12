// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.ProgramData;

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>
    /// One field of a funder report template: its id, its label, where its text comes from, how that text is changed and
    /// how long it may be. A field takes its text from exactly one source: a program-data <see cref="Path"/>, whose
    /// value a <see cref="Transform"/> may change, or a <see cref="BankTag"/>, which fills the field with the latest
    /// answer that carries the tag. The type is immutable, and it refuses an unknown transform or a broken path at the
    /// moment it is made, so a bad template never reaches the mapper.
    /// </summary>
    public sealed class ReportField
    {
        /// <summary>Creates a field.</summary>
        /// <param name="id">The field's id, unique in its template. Not blank.</param>
        /// <param name="label">The field's label, as the funder form writes it. Not blank.</param>
        /// <param name="path">The program-data path the text comes from, or null when the field is filled from the bank.</param>
        /// <param name="bankTag">The topic tag the text comes from, or null when the field is filled from program data.</param>
        /// <param name="transform">The named transform that changes the value, for example <c>sum</c>, or null for none.</param>
        /// <param name="transformArgument">The transform's argument, for example the decimals of <c>round</c>, or null for its default.</param>
        /// <param name="required">True when the report is incomplete without this field.</param>
        /// <param name="limit">The most the field takes, in <paramref name="limitUnit"/>, or 0 for no limit.</param>
        /// <param name="limitUnit">The unit of <paramref name="limit"/>; <see cref="LimitUnit.None"/> when there is no limit.</param>
        /// <exception cref="ArgumentException">A name is blank, both sources or neither are given, the path or the transform is not valid, or the limit is not consistent.</exception>
        /// <exception cref="ArgumentNullException">The id or the label is null.</exception>
        public ReportField(
            string id,
            string label,
            string? path,
            string? bankTag,
            string? transform,
            string? transformArgument,
            bool required,
            int limit,
            LimitUnit limitUnit)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }
            if (label == null)
            {
                throw new ArgumentNullException(nameof(label));
            }
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A report field needs an id.", nameof(id));
            }
            if (string.IsNullOrWhiteSpace(label))
            {
                throw new ArgumentException("A report field needs a label.", nameof(label));
            }
            if (path != null && string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A field path is either null or a path, not blank.", nameof(path));
            }
            if (bankTag != null && string.IsNullOrWhiteSpace(bankTag))
            {
                throw new ArgumentException("A bank tag is either null or a tag, not blank.", nameof(bankTag));
            }
            bool hasPath = path != null;
            bool hasTag = bankTag != null;
            if (hasPath && hasTag)
            {
                throw new ArgumentException(
                    "A field takes its text from one source: a path or a bank tag, not both.",
                    nameof(bankTag));
            }
            if (!hasPath && !hasTag)
            {
                throw new ArgumentException(
                    "A field takes its text from a path or a bank tag.",
                    nameof(path));
            }
            if (transform != null && string.IsNullOrWhiteSpace(transform))
            {
                throw new ArgumentException("A transform is either null or a name, not blank.", nameof(transform));
            }
            if (transformArgument != null && string.IsNullOrWhiteSpace(transformArgument))
            {
                throw new ArgumentException(
                    "A transform argument is either null or a value, not blank.",
                    nameof(transformArgument));
            }
            if (!hasPath && transform != null)
            {
                throw new ArgumentException(
                    "A transform reads program data, so it needs a path, not a bank tag.",
                    nameof(transform));
            }
            if (transformArgument != null && transform == null)
            {
                throw new ArgumentException(
                    "A transform argument needs a transform.",
                    nameof(transformArgument));
            }
            if (transform != null)
            {
                if (!Transforms.IsKnown(transform))
                {
                    throw new ArgumentException(
                        "The transform '" + transform + "' is unknown; the transforms are "
                        + Transforms.NamesText + ".",
                        nameof(transform));
                }
                if (!Transforms.IsArgumentValid(transform, transformArgument))
                {
                    throw new ArgumentException(
                        "The transform '" + transform + "' cannot read the argument '"
                        + transformArgument
                        + "'.",
                        nameof(transformArgument));
                }
            }
            if (limit < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(limit),
                    "A field limit is 0 or more, not " + limit.ToString(CultureInfo.InvariantCulture) + ".");
            }
            if (limit == 0 && limitUnit != LimitUnit.None)
            {
                throw new ArgumentException(
                    "A field with no limit names no unit.",
                    nameof(limitUnit));
            }
            if (limit > 0 && limitUnit == LimitUnit.None)
            {
                throw new ArgumentException(
                    "A field with a limit names its unit: characters or words.",
                    nameof(limitUnit));
            }
            if (limitUnit != LimitUnit.None && limitUnit != LimitUnit.Characters && limitUnit != LimitUnit.Words)
            {
                throw new ArgumentException("The limit unit is not one of the units.", nameof(limitUnit));
            }
            Id = id;
            Label = label;
            Path = path;
            Transform = transform;
            TransformArgument = transformArgument;
            this.required = required;
            this.limit = limit;
            this.limitUnit = limitUnit;
            if (bankTag != null)
            {
                BankTag = BankRules.NormalizeTag(bankTag);
            }
            if (path != null)
            {
                ParsedPath = ProgramDataPath.Parse(path);
            }
        }

        /// <summary>The field's id, unique in its template.</summary>
        public string Id { get; }

        /// <summary>The field's label, as the funder form writes it.</summary>
        public string Label { get; }

        /// <summary>The program-data path the text comes from, or null when the field is filled from the bank.</summary>
        public string? Path { get; }

        /// <summary>The topic tag the text comes from, trimmed and lower-case, or null when it comes from program data.</summary>
        public string? BankTag { get; }

        /// <summary>The named transform that changes the value, or null for none.</summary>
        public string? Transform { get; }

        /// <summary>The transform's argument, or null for its default.</summary>
        public string? TransformArgument { get; }

        /// <summary>True when the report is incomplete without this field.</summary>
        public bool required { get; }

        /// <summary>The most the field takes, in <see cref="limitUnit"/>, or 0 for no limit.</summary>
        public int limit { get; }

        /// <summary>The unit of <see cref="limit"/>, or <see cref="LimitUnit.None"/> when there is no limit.</summary>
        public LimitUnit limitUnit { get; }

        /// <summary>The path as parsed at load, or null when the field is filled from the bank.</summary>
        internal ProgramDataPath? ParsedPath { get; private set; }
    }
}
