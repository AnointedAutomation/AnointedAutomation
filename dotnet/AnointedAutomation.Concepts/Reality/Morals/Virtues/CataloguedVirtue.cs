// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Linq;

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// A catalogued virtue as a first-class <see cref="MoralConcept"/>, so it can be part of an
    /// <see cref="Act"/> that <see cref="Reality.Witness(Act)"/> reads against God's character. It
    /// answers to the entry's own Scripture, upholds the facets the entry declares, and restores what
    /// the entry says it restores. This replaces the hand-written virtue classes: the catalog is the
    /// one definition of each virtue. Added in 4.1.0.
    /// </summary>
    public sealed class CataloguedVirtue : MoralConcept
    {
        /// <summary>
        /// Creates the concept for a catalogued virtue.
        /// </summary>
        /// <param name="entry">The entry.</param>
        /// <exception cref="ArgumentNullException">Thrown when the entry is null.</exception>
        public CataloguedVirtue(VirtueEntry entry)
        {
            if (ReferenceEquals(entry, null))
            {
                throw new ArgumentNullException(nameof(entry));
            }

            Entry = entry;
        }

        /// <summary>The catalog entry.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public VirtueEntry Entry { get; }

        /// <summary>The entry's label.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public override string Name => Entry.Name;

        /// <summary>The entry's restoration.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1997)]
        public override double Restoration => Entry.Restoration;

        /// <summary>The entry's first Scripture reference; all of them are on <see cref="VirtueEntry.References"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1998)]
        public override string Scripture => Entry.References[0].ToString();

        /// <summary>
        /// Whether this virtue embodies a facet of God's character.
        /// </summary>
        /// <param name="facet">The facet.</param>
        /// <returns>True when the entry lists the facet's type as one it upholds.</returns>
        public override bool Upholds(DivineAttribute facet)
        {
            foreach (Type type in Entry.UpholdsFacets)
            {
                if (type.IsInstanceOfType(facet))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
