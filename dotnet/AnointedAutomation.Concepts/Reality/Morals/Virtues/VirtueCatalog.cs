// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// The catalog of virtues, each grounded in Scripture, and the one definition of every virtue in
    /// the library. It mirrors <see cref="SinCatalog"/>: every catalogued virtue is a real entry with
    /// a stable id, and <see cref="Concept(VirtueId)"/> returns the <see cref="CataloguedVirtue"/> for
    /// it, carrying the entry's Scripture, the facets of God's character it upholds, and its
    /// restoration. Love is the deliberate exception: it is the love triad (<see cref="Love"/>), not a
    /// <see cref="MoralConcept"/>, so use <see cref="Love.Agape"/>.
    /// </summary>
    public static partial class VirtueCatalog
    {
        private static readonly IReadOnlyList<VirtueEntry> Empty = Array.AsReadOnly(new VirtueEntry[0]);
        private static readonly Lazy<CatalogData> Loaded = new Lazy<CatalogData>(BuildCatalog);

        /// <summary>Every entry in id order, the nine fruits of the Spirit first.</summary>
        public static IReadOnlyList<VirtueEntry> All => Loaded.Value.AllEntries;

        /// <summary>
        /// Gets a virtue as the <see cref="CataloguedVirtue"/> to put in an <see cref="Act"/> for
        /// <see cref="Reality.Witness(Act)"/>, e.g.
        /// <c>new Act("...", VirtueCatalog.Concept(VirtueId.Compassion))</c>. This replaces the
        /// hand-written virtue classes, which were removed in 4.1.0.
        /// </summary>
        /// <param name="id">A catalogued id other than <see cref="VirtueId.Love"/>.</param>
        /// <returns>The concept (one shared instance per id).</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the id is not catalogued.</exception>
        /// <exception cref="InvalidOperationException">Thrown for <see cref="VirtueId.Love"/>, which is a <see cref="Love"/> and not a <see cref="MoralConcept"/>; use <see cref="Love.Agape"/>.</exception>
        public static CataloguedVirtue Concept(VirtueId id)
        {
            if (id == VirtueId.Love)
            {
                throw new InvalidOperationException("Love is the love triad, not a MoralConcept; use Love.Agape() for love.");
            }

            if (!Loaded.Value.ByConcept.TryGetValue(id, out CataloguedVirtue? concept))
            {
                throw new KeyNotFoundException("No witnessable virtue has id " + (uint)id + ".");
            }

            return concept;
        }

        /// <summary>
        /// Gets an entry by id.
        /// </summary>
        /// <param name="id">The id.</param>
        /// <returns>The entry.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the id is not catalogued (including default(VirtueId), which is 0 and not a member).</exception>
        public static VirtueEntry Get(VirtueId id)
        {
            if (!Loaded.Value.ById.TryGetValue(id, out VirtueEntry? entry))
            {
                throw new KeyNotFoundException("No catalogued virtue has id " + (uint)id + ".");
            }

            return entry;
        }

        /// <summary>
        /// Gets the entries in a category.
        /// </summary>
        /// <param name="category">The category.</param>
        /// <returns>The entries; empty when none.</returns>
        public static IReadOnlyList<VirtueEntry> InCategory(VirtueCategory category) =>
            Loaded.Value.ByCategory.TryGetValue(category, out IReadOnlyList<VirtueEntry>? list) ? list : Empty;

        /// <summary>
        /// Tries to get an entry by id.
        /// </summary>
        /// <param name="id">The id.</param>
        /// <param name="entry">The entry when found.</param>
        /// <returns>True when found.</returns>
        public static bool TryGet(VirtueId id, [NotNullWhen(true)] out VirtueEntry? entry) => Loaded.Value.ById.TryGetValue(id, out entry);

        private static CatalogData BuildCatalog()
        {
            List<VirtueEntry> entries = BuildEntries();
            Dictionary<VirtueId, VirtueEntry> byId = new Dictionary<VirtueId, VirtueEntry>(entries.Count);
            Dictionary<VirtueId, CataloguedVirtue> byConcept = new Dictionary<VirtueId, CataloguedVirtue>(entries.Count);
            Dictionary<VirtueCategory, List<VirtueEntry>> byCategory = new Dictionary<VirtueCategory, List<VirtueEntry>>();
            foreach (VirtueEntry entry in entries)
            {
                // Add throws on a duplicate id, so a bad edit fails at type load, not silently.
                byId.Add(entry.Id, entry);
                if (entry.Id != VirtueId.Love)
                {
                    byConcept.Add(entry.Id, new CataloguedVirtue(entry));
                }

                if (!byCategory.TryGetValue(entry.Category, out List<VirtueEntry>? inCategory))
                {
                    inCategory = new List<VirtueEntry>();
                    byCategory.Add(entry.Category, inCategory);
                }

                inCategory.Add(entry);
            }

            if (entries.Count != Enum.GetValues(typeof(VirtueId)).Length)
            {
                throw new InvalidOperationException("Every VirtueId member needs exactly one catalog entry.");
            }

            if (byConcept.Count != entries.Count - 1)
            {
                throw new InvalidOperationException("Every catalogued virtue except Love needs one concept.");
            }

            Dictionary<VirtueCategory, IReadOnlyList<VirtueEntry>> readOnlyByCategory = new Dictionary<VirtueCategory, IReadOnlyList<VirtueEntry>>();
            foreach (KeyValuePair<VirtueCategory, List<VirtueEntry>> pair in byCategory)
            {
                readOnlyByCategory.Add(pair.Key, pair.Value.AsReadOnly());
            }

            return new CatalogData(entries.AsReadOnly(), byId, byConcept, readOnlyByCategory);
        }

        private sealed class CatalogData
        {
            internal CatalogData(
                IReadOnlyList<VirtueEntry> allEntries,
                Dictionary<VirtueId, VirtueEntry> byId,
                Dictionary<VirtueId, CataloguedVirtue> byConcept,
                Dictionary<VirtueCategory, IReadOnlyList<VirtueEntry>> byCategory)
            {
                AllEntries = allEntries;
                ById = byId;
                ByConcept = byConcept;
                ByCategory = byCategory;
            }

            internal IReadOnlyList<VirtueEntry> AllEntries { get; }
            internal Dictionary<VirtueCategory, IReadOnlyList<VirtueEntry>> ByCategory { get; }
            internal Dictionary<VirtueId, CataloguedVirtue> ByConcept { get; }
            internal Dictionary<VirtueId, VirtueEntry> ById { get; }
        }
    }
}
