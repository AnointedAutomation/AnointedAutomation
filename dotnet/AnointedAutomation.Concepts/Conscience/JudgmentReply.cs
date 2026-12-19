// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// A validated judgment reply: what the model reported about the two tenets and every charter facet,
    /// the neighbors it named, whether it is certain, why not, a more loving alternative, and a summary.
    /// It reports facts only; the verdict is decided by deterministic code. Immutable.
    /// </summary>
    public sealed record JudgmentReply
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="JudgmentReply"/> record.
        /// </summary>
        /// <param name="tenets">Whether each tenet is upheld; both tenets are required.</param>
        /// <param name="upheld">The facets answered upheld, in charter order.</param>
        /// <param name="violated">The facets answered violated, in charter order.</param>
        /// <param name="affected">The neighbors the reply named.</param>
        /// <param name="certain">Whether the model is certain of every effect it reported.</param>
        /// <param name="uncertainty">Why it is not certain; empty when it is certain.</param>
        /// <param name="lovingAlternative">A more loving alternative, or null.</param>
        /// <param name="summary">The reply's summary in plain words; not blank.</param>
        /// <exception cref="ArgumentNullException">A required argument is null.</exception>
        /// <exception cref="ArgumentException">The summary is blank.</exception>
        public JudgmentReply(
            IReadOnlyDictionary<Tenet, bool> tenets,
            IReadOnlyList<CharterFacetId> upheld,
            IReadOnlyList<CharterFacetId> violated,
            IReadOnlyList<Neighbor> affected,
            bool certain,
            string uncertainty,
            string? lovingAlternative,
            string summary)
        {
            if (tenets == null)
            {
                throw new ArgumentNullException(nameof(tenets));
            }

            if (upheld == null)
            {
                throw new ArgumentNullException(nameof(upheld));
            }

            if (violated == null)
            {
                throw new ArgumentNullException(nameof(violated));
            }

            if (affected == null)
            {
                throw new ArgumentNullException(nameof(affected));
            }

            if (uncertainty == null)
            {
                throw new ArgumentNullException(nameof(uncertainty));
            }

            if (string.IsNullOrWhiteSpace(summary))
            {
                throw new ArgumentException("A judgment reply needs its summary.", nameof(summary));
            }

            Dictionary<Tenet, bool> tenetCopy = new Dictionary<Tenet, bool>();
            foreach (KeyValuePair<Tenet, bool> pair in tenets)
            {
                tenetCopy.Add(pair.Key, pair.Value);
            }

            Tenets = tenetCopy;
            Upheld = CopyOf(upheld, nameof(upheld));
            Violated = CopyOf(violated, nameof(violated));
            Affected = CopyOf(affected, nameof(affected));
            Certain = certain;
            Uncertainty = uncertainty;
            LovingAlternative = lovingAlternative;
            Summary = summary;
        }

        /// <summary>Gets whether each tenet is upheld.</summary>
        public IReadOnlyDictionary<Tenet, bool> Tenets { get; }

        /// <summary>Gets the facets answered upheld, in charter order.</summary>
        public IReadOnlyList<CharterFacetId> Upheld { get; }

        /// <summary>Gets the facets answered violated, in charter order.</summary>
        public IReadOnlyList<CharterFacetId> Violated { get; }

        /// <summary>Gets the neighbors the reply named.</summary>
        public IReadOnlyList<Neighbor> Affected { get; }

        /// <summary>Gets whether the model is certain of every effect it reported.</summary>
        public bool Certain { get; }

        /// <summary>Gets why the model is not certain; empty when it is certain.</summary>
        public string Uncertainty { get; }

        /// <summary>Gets a more loving alternative, or null.</summary>
        public string? LovingAlternative { get; }

        /// <summary>Gets the reply's summary in plain words.</summary>
        public string Summary { get; }

        private static IReadOnlyList<T> CopyOf<T>(IReadOnlyList<T> items, string parameterName)
        {
            T[] copy = new T[items.Count];
            for (int i = 0; i < copy.Length; i++)
            {
                copy[i] = items[i];
            }

            return Array.AsReadOnly(copy);
        }
    }
}
