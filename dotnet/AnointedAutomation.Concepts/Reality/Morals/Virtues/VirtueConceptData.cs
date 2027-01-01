// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Linq;

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// The shared reading of a catalogued virtue's entry, used by <see cref="CataloguedVirtue"/>
    /// and <see cref="FruitOfTheSpirit"/> so both answer identically for the same id.
    /// </summary>
    internal static class VirtueConceptData
    {
        /// <summary>
        /// Gets the entry's label.
        /// </summary>
        /// <param name="entry">The catalog entry.</param>
        /// <returns>The label.</returns>
        internal static string NameOf(VirtueEntry entry) => entry.Name;

        /// <summary>
        /// Gets the entry's restoration.
        /// </summary>
        /// <param name="entry">The catalog entry.</param>
        /// <returns>The restoration.</returns>
        internal static double RestorationOf(VirtueEntry entry) => entry.Restoration;

        /// <summary>
        /// Gets the entry's first Scripture reference as text.
        /// </summary>
        /// <param name="entry">The catalog entry.</param>
        /// <returns>The first Scripture reference.</returns>
        internal static string ScriptureOf(VirtueEntry entry) => entry.References[0].ToString();

        /// <summary>
        /// Determines whether the entry embodies a facet of God's character.
        /// </summary>
        /// <param name="entry">The catalog entry.</param>
        /// <param name="facet">The facet.</param>
        /// <returns>True when the entry lists the facet's type as one it upholds.</returns>
        internal static bool Upholds(VirtueEntry entry, DivineAttribute facet)
        {
            return entry.UpholdsFacets.Any(type => type.IsInstanceOfType(facet));
        }
    }
}
