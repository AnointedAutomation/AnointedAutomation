// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// An ordered list of normalizers per field, applied in plan order. Never mutates its input.
    /// </summary>
    public sealed class NormalizationPlan
    {
        /// <summary>
        /// Creates a plan from the normalizers for each field, in the order provided for that field.
        /// </summary>
        /// <param name="normalizersByField">The normalizers per field name, in plan order.</param>
        /// <exception cref="ArgumentNullException"><paramref name="normalizersByField"/> is null.</exception>
        /// <exception cref="ArgumentException">A field name is blank, a normalizer list is null, or a list contains a null normalizer.</exception>
        public NormalizationPlan(IReadOnlyDictionary<string, IReadOnlyList<INormalizer>> normalizersByField)
        {
            if (normalizersByField == null)
            {
                throw new ArgumentNullException(nameof(normalizersByField));
            }

            Dictionary<string, IReadOnlyList<INormalizer>> copied = new Dictionary<string, IReadOnlyList<INormalizer>>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, IReadOnlyList<INormalizer>> entry in normalizersByField)
            {
                if (string.IsNullOrWhiteSpace(entry.Key))
                {
                    throw new ArgumentException("A normalizer plan field name must not be blank.", nameof(normalizersByField));
                }

                if (entry.Value == null)
                {
                    throw new ArgumentException(
                        "The normalizer list for field '" + entry.Key + "' is null.",
                        nameof(normalizersByField));
                }

                List<INormalizer> normalizers = new List<INormalizer>(entry.Value.Count);
                for (int index = 0; index < entry.Value.Count; index++)
                {
                    INormalizer normalizer = entry.Value[index];
                    if (normalizer == null)
                    {
                        throw new ArgumentException(
                            "The normalizer list for field '" + entry.Key + "' contains a null normalizer.",
                            nameof(normalizersByField));
                    }

                    normalizers.Add(normalizer);
                }

                copied[entry.Key] = normalizers.AsReadOnly();
            }

            NormalizersByField = new ReadOnlyDictionary<string, IReadOnlyList<INormalizer>>(copied);
        }

        /// <summary>Gets the normalizers per field name, in plan order.</summary>
        public IReadOnlyDictionary<string, IReadOnlyList<INormalizer>> NormalizersByField { get; }

        /// <summary>
        /// Normalizes one value of one field by running every normalizer for that field in plan order. A field
        /// with no normalizers keeps its value, and a null value stays null.
        /// </summary>
        /// <param name="field">The field name. Not null.</param>
        /// <param name="value">The value to normalize, or null.</param>
        /// <returns>The normalized value, or null when <paramref name="value"/> is null.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="field"/> is null.</exception>
        public string? Normalize(string field, string? value)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            string? result = value;
            if (NormalizersByField.TryGetValue(field, out IReadOnlyList<INormalizer>? normalizers))
            {
                for (int index = 0; index < normalizers.Count; index++)
                {
                    result = normalizers[index].Normalize(result);
                }
            }

            return result;
        }
    }
}
