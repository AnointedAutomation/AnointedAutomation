// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// The catalog of virtues, each grounded in Scripture and reasoned from the Greek of the New Testament and the
    /// Hebrew of the Old Testament, with the fruit of the Spirit as its first category. Built once; lookups by id and
    /// category are precomputed dictionaries. Every catalogued sin names at least one opposing virtue through
    /// <see cref="Opposing(SinId)"/>. Engine agnostic.
    /// </summary>
    public static partial class VirtueCatalog
    {
        private static readonly IReadOnlyList<VirtueEntry> AllEntries;
        private static readonly Dictionary<VirtueId, VirtueEntry> ById;
        private static readonly Dictionary<VirtueCategory, IReadOnlyList<VirtueEntry>> ByCategory;
        private static readonly Dictionary<VirtueId, MoralConcept> Concepts;
        private static readonly IReadOnlyList<VirtueEntry> Empty = Array.AsReadOnly(new VirtueEntry[0]);

        static VirtueCatalog()
        {
            List<VirtueEntry> entries = BuildEntries();
            ById = new Dictionary<VirtueId, VirtueEntry>(entries.Count);
            Dictionary<VirtueCategory, List<VirtueEntry>> cat = new Dictionary<VirtueCategory, List<VirtueEntry>>();
            foreach (VirtueEntry entry in entries)
            {
                // Add throws on a duplicate id, so a bad edit fails at type load, not silently.
                ById.Add(entry.Id, entry);
                if (!cat.TryGetValue(entry.Category, out List<VirtueEntry>? inCat))
                {
                    inCat = new List<VirtueEntry>();
                    cat.Add(entry.Category, inCat);
                }

                inCat.Add(entry);
            }

            AllEntries = entries.AsReadOnly();
            ByCategory = new Dictionary<VirtueCategory, IReadOnlyList<VirtueEntry>>();
            foreach (KeyValuePair<VirtueCategory, List<VirtueEntry>> pair in cat)
            {
                ByCategory.Add(pair.Key, pair.Value.AsReadOnly());
            }

            Concepts = BuildConcepts(ById);
        }

        /// <summary>Every entry in catalogue order.</summary>
        public static IReadOnlyList<VirtueEntry> All
        {
            get
            {
                return AllEntries;
            }
        }

        /// <summary>
        /// Gets an entry by id.
        /// </summary>
        /// <param name="id">The id.</param>
        /// <returns>The entry.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the id is not catalogued (including default(VirtueId), which is 0 and not a member).</exception>
        public static VirtueEntry Get(VirtueId id)
        {
            if (!ById.TryGetValue(id, out VirtueEntry? entry))
            {
                throw new KeyNotFoundException("No catalogued virtue has id " + (uint)id + ".");
            }

            return entry;
        }

        /// <summary>
        /// Gets a virtue as a <see cref="MoralConcept"/> to put in an <see cref="Act"/> for
        /// <see cref="Reality.Witness(Act)"/>, e.g. <c>new Act("...", VirtueCatalog.Concept(VirtueId.Love))</c>.
        /// </summary>
        /// <param name="id">A catalogued id.</param>
        /// <returns>The concept (one shared instance per id).</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the id is not catalogued.</exception>
        public static MoralConcept Concept(VirtueId id)
        {
            if (!Concepts.TryGetValue(id, out MoralConcept? concept))
            {
                throw new KeyNotFoundException("No catalogued virtue has id " + (uint)id + ".");
            }

            return concept;
        }

        /// <summary>
        /// Tries to get an entry by id.
        /// </summary>
        /// <param name="id">The id.</param>
        /// <param name="entry">The entry when found.</param>
        /// <returns>True when found.</returns>
        public static bool TryGet(VirtueId id, [NotNullWhen(true)] out VirtueEntry? entry)
        {
            return ById.TryGetValue(id, out entry);
        }

        /// <summary>
        /// Gets the entries in a category.
        /// </summary>
        /// <param name="category">The category.</param>
        /// <returns>The entries; empty when none.</returns>
        public static IReadOnlyList<VirtueEntry> InCategory(VirtueCategory category)
        {
            if (ByCategory.TryGetValue(category, out IReadOnlyList<VirtueEntry>? list))
            {
                return list;
            }

            return Empty;
        }

        /// <summary>
        /// Gets the nine fruit of the Spirit in the order of Galatians 5:22-23.
        /// </summary>
        /// <returns>The nine entries.</returns>
        public static IReadOnlyList<VirtueEntry> FruitsOfTheSpirit()
        {
            return InCategory(VirtueCategory.FruitOfTheSpirit);
        }
    }
}
