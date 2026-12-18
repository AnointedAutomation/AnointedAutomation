// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Matching
{
    /// <summary>
    /// One named field of a candidate record: how to read its text and how much its similarity weighs in the score.
    /// </summary>
    /// <typeparam name="T">The candidate record type.</typeparam>
    public sealed class MatchField<T>
    {
        /// <summary>
        /// Creates a match field and checks its name, weight and selector up front.
        /// </summary>
        /// <param name="name">The unique field name, used in <see cref="FieldContribution.FieldName"/>.</param>
        /// <param name="weight">The finite weight greater than 0 that this field contributes to the denominator.</param>
        /// <param name="selector">Reads the field text from a record; null means the field is missing on that side.</param>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> or <paramref name="selector"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="name"/> is empty or white space.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="weight"/> is not finite or is 0 or less.</exception>
        public MatchField(string name, double weight, Func<T, string?> selector)
        {
            if (object.ReferenceEquals(name, null))
            {
                throw new ArgumentNullException(nameof(name));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("The field name must not be empty or white space, but it is '" + name + "'.", nameof(name));
            }

            if (!double.IsFinite(weight) || weight <= 0.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(weight),
                    weight,
                    "The field weight must be finite and greater than 0, but it is " + weight + ".");
            }

            if (object.ReferenceEquals(selector, null))
            {
                throw new ArgumentNullException(nameof(selector));
            }

            Name = name;
            Weight = weight;
            Selector = selector;
        }

        /// <summary>Gets the unique field name.</summary>
        public string Name { get; }

        /// <summary>Gets the finite weight greater than 0 used to weigh this field.</summary>
        public double Weight { get; }

        /// <summary>Gets the selector that reads this field from a record; null means the field is missing.</summary>
        public Func<T, string?> Selector { get; }
    }
}
