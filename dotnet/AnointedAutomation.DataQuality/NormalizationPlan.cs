// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// An ordered list of normalizers applied to one field value, in plan order. Never mutates its input.
    /// </summary>
    public sealed class NormalizationPlan
    {
        private readonly List<INormalizer> normalizers = new List<INormalizer>();

        /// <summary>
        /// Creates a plan from the given normalizers, in the order provided.
        /// </summary>
        /// <param name="normalizers">The normalizers to run, in plan order.</param>
        /// <exception cref="ArgumentNullException"><paramref name="normalizers"/> is null, or contains a null element.</exception>
        public NormalizationPlan(params INormalizer[] normalizers)
        {
            if (normalizers == null)
            {
                throw new ArgumentNullException(nameof(normalizers));
            }

            foreach (INormalizer normalizer in normalizers)
            {
                Add(normalizer);
            }
        }

        /// <summary>
        /// Creates a plan from the given normalizers, in enumeration order.
        /// </summary>
        /// <param name="normalizers">The normalizers to run, in plan order.</param>
        /// <exception cref="ArgumentNullException"><paramref name="normalizers"/> is null, or contains a null element.</exception>
        public NormalizationPlan(IEnumerable<INormalizer> normalizers)
        {
            if (normalizers == null)
            {
                throw new ArgumentNullException(nameof(normalizers));
            }

            foreach (INormalizer normalizer in normalizers)
            {
                Add(normalizer);
            }
        }

        /// <summary>
        /// Appends a normalizer to the end of the plan.
        /// </summary>
        /// <param name="normalizer">The normalizer to add.</param>
        /// <exception cref="ArgumentNullException"><paramref name="normalizer"/> is null.</exception>
        public void Add(INormalizer normalizer)
        {
            if (normalizer == null)
            {
                throw new ArgumentNullException(nameof(normalizer));
            }

            normalizers.Add(normalizer);
        }

        /// <summary>Gets the normalizers in plan order.</summary>
        public IReadOnlyList<INormalizer> Normalizers
        {
            get { return normalizers; }
        }

        /// <summary>
        /// Normalizes one value by running every normalizer in plan order. A null value stays null.
        /// </summary>
        /// <param name="value">The value to normalize, or null.</param>
        /// <returns>The normalized value, or null when <paramref name="value"/> is null.</returns>
        public string? Normalize(string? value)
        {
            string? result = value;
            foreach (INormalizer normalizer in normalizers)
            {
                result = normalizer.Normalize(result);
            }

            return result;
        }
    }
}
