// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// One catalogued virtue: its stable id, short label, category, the original-language terms
    /// that name it (for the fruit of the Spirit), a note (including Orthodox and deuterocanonical
    /// parallels), the facets of God's character it upholds, how much it restores, and the Scripture
    /// it is grounded in. Immutable.
    /// </summary>
    public sealed class VirtueEntry
    {
        /// <summary>
        /// Creates a catalogued virtue.
        /// </summary>
        /// <param name="id">Stable id; must be a defined member (so never 0).</param>
        /// <param name="name">Short label.</param>
        /// <param name="category">Category; must be a defined member.</param>
        /// <param name="terms">The Greek term, Hebrew term (each empty when not applicable), and note.</param>
        /// <param name="restoration">How much this virtue restores broken order, from 0.0 to 1.0.</param>
        /// <param name="upholdsFacets">At least one <see cref="DivineAttribute"/> type this virtue upholds, each listed once.</param>
        /// <param name="references">At least one Scripture reference.</param>
        /// <exception cref="ArgumentException">Thrown when the id or category is not a defined member, the name or references are missing, a facet is not a <see cref="DivineAttribute"/> type or is listed twice, or the facets are missing.</exception>
        /// <exception cref="ArgumentNullException">Thrown when the Greek term, Hebrew term or note is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the restoration is outside 0.0 to 1.0.</exception>
        public VirtueEntry(VirtueId id, string name, VirtueCategory category, (string GreekTerm, string HebrewTerm, string Note) terms, double restoration, Type[] upholdsFacets, params ScriptureReference[] references)
        {
            ValidateIdentity(id, name, category);
            ValidateReferences(references);
            ValidateTerms(terms.GreekTerm, terms.HebrewTerm, terms.Note);
            ValidateRestoration(restoration);
            Type[] copiedFacets = CopyFacets(upholdsFacets);

            Id = id;
            Name = name;
            Category = category;
            GreekTerm = terms.GreekTerm;
            HebrewTerm = terms.HebrewTerm;
            Note = terms.Note;
            Restoration = restoration;
            UpholdsFacets = Array.AsReadOnly(copiedFacets);
            References = Array.AsReadOnly((ScriptureReference[])references.Clone());
        }

        /// <summary>The category.</summary>
        public VirtueCategory Category { get; }

        /// <summary>The Greek term with its transliteration, or empty when not applicable.</summary>
        public string GreekTerm { get; }

        /// <summary>The Hebrew term with its transliteration, or empty when not applicable.</summary>
        public string HebrewTerm { get; }

        /// <summary>Stable id; persist this.</summary>
        public VirtueId Id { get; }

        /// <summary>Short label.</summary>
        public string Name { get; }

        /// <summary>A note, such as an Orthodox or deuterocanonical parallel, or empty.</summary>
        public string Note { get; }

        /// <summary>The Scripture this virtue is grounded in.</summary>
        public IReadOnlyList<ScriptureReference> References { get; }

        /// <summary>How much this virtue restores broken order, from 0.0 (none) to 1.0 (full).</summary>
        public double Restoration { get; }

        /// <summary>
        /// The facets of God's character this virtue upholds, as their <see cref="DivineAttribute"/>
        /// types. <see cref="CataloguedVirtue.Upholds(DivineAttribute)"/> answers from this list.
        /// </summary>
        public IReadOnlyList<Type> UpholdsFacets { get; }

        /// <summary>
        /// Returns the label.
        /// </summary>
        /// <returns>The label.</returns>
        public override string ToString() => Name;

        private static Type[] CopyFacets(Type[] upholdsFacets)
        {
            if (ReferenceEquals(upholdsFacets, null) || upholdsFacets.Length == 0)
            {
                throw new ArgumentException("A catalogued virtue needs at least one facet it upholds.", nameof(upholdsFacets));
            }

            Type[] copiedFacets = (Type[])upholdsFacets.Clone();
            for (int i = 0; i < copiedFacets.Length; i++)
            {
                if (ReferenceEquals(copiedFacets[i], null))
                {
                    throw new ArgumentException("A facet type cannot be null.", nameof(upholdsFacets));
                }

                if (!typeof(DivineAttribute).IsAssignableFrom(copiedFacets[i]))
                {
                    throw new ArgumentException("A facet must be a DivineAttribute type.", nameof(upholdsFacets));
                }

                for (int j = 0; j < i; j++)
                {
                    if (copiedFacets[j] == copiedFacets[i])
                    {
                        throw new ArgumentException("A facet is listed twice.", nameof(upholdsFacets));
                    }
                }
            }

            return copiedFacets;
        }

        private static void ValidateIdentity(VirtueId id, string name, VirtueCategory category)
        {
            if (!Enum.IsDefined(typeof(VirtueId), id))
            {
                throw new ArgumentException("The id is not a catalogued VirtueId member.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A catalogued virtue needs a name.", nameof(name));
            }

            if (!Enum.IsDefined(typeof(VirtueCategory), category))
            {
                throw new ArgumentException("A catalogued virtue needs a defined category.", nameof(category));
            }
        }

        private static void ValidateReferences(ScriptureReference[] references)
        {
            if (ReferenceEquals(references, null) || references.Length == 0)
            {
                throw new ArgumentException("A catalogued virtue needs at least one Scripture reference.", nameof(references));
            }
        }

        private static void ValidateRestoration(double restoration)
        {
            if (double.IsNaN(restoration) || restoration < 0.0 || restoration > 1.0)
            {
                throw new ArgumentOutOfRangeException(nameof(restoration), restoration, "Restoration runs from 0.0 to 1.0.");
            }
        }

        private static void ValidateTerms(string greekTerm, string hebrewTerm, string note)
        {
            if (ReferenceEquals(greekTerm, null))
            {
                throw new ArgumentNullException(nameof(greekTerm));
            }

            if (ReferenceEquals(hebrewTerm, null))
            {
                throw new ArgumentNullException(nameof(hebrewTerm));
            }

            if (ReferenceEquals(note, null))
            {
                throw new ArgumentNullException(nameof(note));
            }
        }
    }
}
