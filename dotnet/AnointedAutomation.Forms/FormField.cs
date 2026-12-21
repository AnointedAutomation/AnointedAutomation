// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AnointedAutomation.Forms
{
    /// <summary>
    /// One field definition in a form schema: an id, a kind, a required flag, and kind-specific bounds.
    /// </summary>
    public sealed class FormField
    {
        private FormField(FieldInput input)
        {
            Id = input.Id;
            Kind = input.Kind;
            Required = input.Required;
            MinLength = input.MinLength;
            MaxLength = input.MaxLength;
            Min = input.Min;
            Max = input.Max;
            MinDate = input.MinDate;
            MaxDate = input.MaxDate;
            Choices = input.Choices;
        }

        /// <summary>
        /// The allowed choices; null for other kinds. Applies to <see cref="FieldKind.Choice"/>.
        /// </summary>
        public IReadOnlyList<string>? Choices { get; }
        /// <summary>
        /// The dot-path id of the field, for example <c>address.city</c>.
        /// </summary>
        public string Id { get; }
        /// <summary>
        /// The kind of data the field accepts.
        /// </summary>
        public FieldKind Kind { get; }
        /// <summary>
        /// Maximum value; null means no bound. Applies to <see cref="FieldKind.Number"/>.
        /// </summary>
        public decimal? Max { get; }
        /// <summary>
        /// Maximum date; null means no bound. Applies to <see cref="FieldKind.Date"/>.
        /// </summary>
        public DateOnly? MaxDate { get; }
        /// <summary>
        /// Maximum text length, in user-perceived characters; null means no bound. Applies to <see cref="FieldKind.Text"/>.
        /// </summary>
        public int? MaxLength { get; }
        /// <summary>
        /// Minimum value; null means no bound. Applies to <see cref="FieldKind.Number"/>.
        /// </summary>
        public decimal? Min { get; }
        /// <summary>
        /// Minimum date; null means no bound. Applies to <see cref="FieldKind.Date"/>.
        /// </summary>
        public DateOnly? MinDate { get; }
        /// <summary>
        /// Minimum text length, in user-perceived characters; null means no bound. Applies to <see cref="FieldKind.Text"/>.
        /// </summary>
        public int? MinLength { get; }
        /// <summary>
        /// True when the field must be supplied.
        /// </summary>
        public bool Required { get; }

        /// <summary>
        /// Creates a boolean field.
        /// </summary>
        /// <param name="id">The dot-path id of the field.</param>
        /// <param name="required">True when the field must be supplied.</param>
        /// <returns>A boolean field.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> is null.</exception>
        public static FormField Boolean(string id, bool required)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            return new FormField(new FieldInput(id, FieldKind.Boolean, required));
        }

        /// <summary>
        /// Creates a choice field.
        /// </summary>
        /// <param name="id">The dot-path id of the field.</param>
        /// <param name="required">True when the field must be supplied.</param>
        /// <param name="choices">The allowed choices.</param>
        /// <returns>A choice field.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> or <paramref name="choices"/> is null.</exception>
        public static FormField Choice(string id, bool required, IReadOnlyList<string> choices)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (choices == null)
            {
                throw new ArgumentNullException(nameof(choices));
            }

            return new FormField(new FieldInput(id, FieldKind.Choice, required) { Choices = choices });
        }

        /// <summary>
        /// Creates a date field.
        /// </summary>
        /// <param name="id">The dot-path id of the field.</param>
        /// <param name="required">True when the field must be supplied.</param>
        /// <param name="min">Minimum date, or null for no bound.</param>
        /// <param name="max">Maximum date, or null for no bound.</param>
        /// <returns>A date field.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> is null.</exception>
        public static FormField Date(string id, bool required, DateOnly? min, DateOnly? max)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            return new FormField(new FieldInput(id, FieldKind.Date, required) { MinDate = min, MaxDate = max });
        }

        /// <summary>
        /// Creates a number field.
        /// </summary>
        /// <param name="id">The dot-path id of the field.</param>
        /// <param name="required">True when the field must be supplied.</param>
        /// <param name="min">Minimum value, or null for no bound.</param>
        /// <param name="max">Maximum value, or null for no bound.</param>
        /// <returns>A number field.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> is null.</exception>
        public static FormField Number(string id, bool required, decimal? min, decimal? max)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            return new FormField(new FieldInput(id, FieldKind.Number, required) { Min = min, Max = max });
        }

        /// <summary>
        /// Creates a text field.
        /// </summary>
        /// <param name="id">The dot-path id of the field.</param>
        /// <param name="required">True when the field must be supplied.</param>
        /// <param name="minLength">Minimum length, or null for no bound.</param>
        /// <param name="maxLength">Maximum length, or null for no bound.</param>
        /// <returns>A text field.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> is null.</exception>
        public static FormField Text(string id, bool required, int? minLength, int? maxLength)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            return new FormField(new FieldInput(id, FieldKind.Text, required) { MinLength = minLength, MaxLength = maxLength });
        }

        private sealed record FieldInput(string Id, FieldKind Kind, bool Required)
        {
            public IReadOnlyList<string>? Choices { get; init; }
            public decimal? Max { get; init; }
            public DateOnly? MaxDate { get; init; }
            public int? MaxLength { get; init; }
            public decimal? Min { get; init; }
            public DateOnly? MinDate { get; init; }
            public int? MinLength { get; init; }
        }
    }
}
