// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// The catalog of virtues, each grounded in Scripture. Built once; lookups by id and category are
    /// precomputed dictionaries. It mirrors <see cref="SinCatalog"/>: every catalogued virtue is a
    /// real entry with a stable id, and <see cref="Concept(VirtueId)"/> returns the engine's existing
    /// <see cref="MoralConcept"/> for it. Love is the deliberate exception: it is the love triad
    /// (<see cref="Love"/>), not a <see cref="MoralConcept"/>, so use <see cref="Love.Agape"/>.
    /// </summary>
    public static partial class VirtueCatalog
    {
        private static readonly IReadOnlyList<VirtueEntry> AllEntries;
        private static readonly Dictionary<VirtueId, VirtueEntry> ById;
        private static readonly Dictionary<VirtueCategory, IReadOnlyList<VirtueEntry>> ByCategory;
        private static readonly Dictionary<VirtueId, MoralConcept> ByConcept;
        private static readonly IReadOnlyList<VirtueEntry> Empty = Array.AsReadOnly(new VirtueEntry[0]);

        static VirtueCatalog()
        {
            List<VirtueEntry> entries = BuildEntries();
            ById = new Dictionary<VirtueId, VirtueEntry>(entries.Count);
            ByConcept = BuildConcepts();
            Dictionary<VirtueCategory, List<VirtueEntry>> byCategory = new Dictionary<VirtueCategory, List<VirtueEntry>>();
            foreach (VirtueEntry entry in entries)
            {
                // Add throws on a duplicate id, so a bad edit fails at type load, not silently.
                ById.Add(entry.Id, entry);
                if (entry.Id != VirtueId.Love && !ByConcept.ContainsKey(entry.Id))
                {
                    throw new InvalidOperationException("Virtue " + entry.Id + " has no engine concept.");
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

            AllEntries = entries.AsReadOnly();
            ByCategory = new Dictionary<VirtueCategory, IReadOnlyList<VirtueEntry>>();
            foreach (KeyValuePair<VirtueCategory, List<VirtueEntry>> pair in byCategory)
            {
                ByCategory.Add(pair.Key, pair.Value.AsReadOnly());
            }
        }

        /// <summary>Every entry in id order, the nine fruits of the Spirit first.</summary>
        public static IReadOnlyList<VirtueEntry> All => AllEntries;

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
        /// Gets a virtue as the engine's <see cref="MoralConcept"/> to put in an <see cref="Act"/>
        /// for <see cref="Reality.Witness(Act)"/>, e.g.
        /// <c>new Act("...", VirtueCatalog.Concept(VirtueId.Compassion))</c>.
        /// </summary>
        /// <param name="id">A catalogued id other than <see cref="VirtueId.Love"/>.</param>
        /// <returns>The concept (one shared instance per id).</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the id is not catalogued.</exception>
        /// <exception cref="InvalidOperationException">Thrown for <see cref="VirtueId.Love"/>, which is a <see cref="Love"/> and not a <see cref="MoralConcept"/>; use <see cref="Love.Agape"/>.</exception>
        public static MoralConcept Concept(VirtueId id)
        {
            if (id == VirtueId.Love)
            {
                throw new InvalidOperationException("Love is the love triad, not a MoralConcept; use Love.Agape() for love.");
            }

            if (!ByConcept.TryGetValue(id, out MoralConcept? concept))
            {
                throw new KeyNotFoundException("No witnessable virtue has id " + (uint)id + ".");
            }

            return concept;
        }

        /// <summary>
        /// Tries to get an entry by id.
        /// </summary>
        /// <param name="id">The id.</param>
        /// <param name="entry">The entry when found.</param>
        /// <returns>True when found.</returns>
        public static bool TryGet(VirtueId id, [NotNullWhen(true)] out VirtueEntry? entry) => ById.TryGetValue(id, out entry);

        /// <summary>
        /// Gets the entries in a category.
        /// </summary>
        /// <param name="category">The category.</param>
        /// <returns>The entries; empty when none.</returns>
        public static IReadOnlyList<VirtueEntry> InCategory(VirtueCategory category) =>
            ByCategory.TryGetValue(category, out IReadOnlyList<VirtueEntry>? list) ? list : Empty;

        /// <summary>
        /// Builds the engine's concept for every catalogued virtue except Love.
        /// </summary>
        /// <returns>The concept per id.</returns>
        private static Dictionary<VirtueId, MoralConcept> BuildConcepts()
        {
            Dictionary<VirtueId, MoralConcept> concepts = new Dictionary<VirtueId, MoralConcept>(58);
            concepts.Add(VirtueId.Joy, new Joy());
            concepts.Add(VirtueId.Peace, new Peace());
            concepts.Add(VirtueId.Patience, new Patience());
            concepts.Add(VirtueId.Kindness, new Kindness());
            concepts.Add(VirtueId.Goodness, new Goodness());
            concepts.Add(VirtueId.Fidelity, new Fidelity());
            concepts.Add(VirtueId.Gentleness, new Gentleness());
            concepts.Add(VirtueId.SelfControl, new SelfControl());
            concepts.Add(VirtueId.Worship, new Worship());
            concepts.Add(VirtueId.ObedienceToGod, new ObedienceToGod());
            concepts.Add(VirtueId.Repentance, new Repentance());
            concepts.Add(VirtueId.Trust, new Trust());
            concepts.Add(VirtueId.CovenantFaithfulness, new CovenantFaithfulness());
            concepts.Add(VirtueId.Humility, new Humility());
            concepts.Add(VirtueId.Reverence, new Reverence());
            concepts.Add(VirtueId.Thankfulness, new Thankfulness());
            concepts.Add(VirtueId.Contentment, new Contentment());
            concepts.Add(VirtueId.PovertyOfSpirit, new PovertyOfSpirit());
            concepts.Add(VirtueId.HungerForRighteousness, new HungerForRighteousness());
            concepts.Add(VirtueId.Purity, new Purity());
            concepts.Add(VirtueId.Compassion, new Compassion());
            concepts.Add(VirtueId.Forgiveness, new Forgiveness());
            concepts.Add(VirtueId.Hospitality, new Hospitality());
            concepts.Add(VirtueId.Generosity, new Generosity());
            concepts.Add(VirtueId.HonoringTheVulnerable, new HonoringTheVulnerable());
            concepts.Add(VirtueId.Peacemaking, new Peacemaking());
            concepts.Add(VirtueId.Friendship, new Friendship());
            concepts.Add(VirtueId.Comfort, new Comfort());
            concepts.Add(VirtueId.Meekness, new Meekness());
            concepts.Add(VirtueId.Mourning, new Mourning());
            concepts.Add(VirtueId.Provision, new Provision());
            concepts.Add(VirtueId.Grace, new Grace());
            concepts.Add(VirtueId.Righteousness, new Righteousness());
            concepts.Add(VirtueId.JustRecompense, new JustRecompense());
            concepts.Add(VirtueId.Pardon, new Pardon());
            concepts.Add(VirtueId.Deliverance, new Deliverance());
            concepts.Add(VirtueId.DefendingTheWeak, new DefendingTheWeak());
            concepts.Add(VirtueId.Atonement, new Atonement());
            concepts.Add(VirtueId.FeedingTheHungry, new FeedingTheHungry());
            concepts.Add(VirtueId.GivingDrink, new GivingDrink());
            concepts.Add(VirtueId.ClothingTheNaked, new ClothingTheNaked());
            concepts.Add(VirtueId.CaringForTheSick, new CaringForTheSick());
            concepts.Add(VirtueId.VisitingThePrisoner, new VisitingThePrisoner());
            concepts.Add(VirtueId.CourageousFaith, new CourageousFaith());
            concepts.Add(VirtueId.SelfSacrifice, new SelfSacrifice());
            concepts.Add(VirtueId.Protection, new Protection());
            concepts.Add(VirtueId.Trustworthiness, new Trustworthiness());
            concepts.Add(VirtueId.PromiseFulfilled, new PromiseFulfilled());
            concepts.Add(VirtueId.Endurance, new Endurance());
            concepts.Add(VirtueId.Diligence, new Diligence());
            concepts.Add(VirtueId.Integrity, new Integrity());
            concepts.Add(VirtueId.Healing, new Healing());
            concepts.Add(VirtueId.RestoringLife, new RestoringLife());
            concepts.Add(VirtueId.CreationOrder, new CreationOrder());
            concepts.Add(VirtueId.RejoicingInTruth, new RejoicingInTruth());
            concepts.Add(VirtueId.Wisdom, new Wisdom());
            concepts.Add(VirtueId.Discernment, new Discernment());
            concepts.Add(VirtueId.TeachingTruth, new TeachingTruth());
            return concepts;
        }
    }
}
