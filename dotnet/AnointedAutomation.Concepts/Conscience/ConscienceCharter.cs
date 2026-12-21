// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// The conscience charter as data: the two tenets of Matthew 22:37-40 with God first, every verse of
    /// 1 Corinthians 13 (KJV) in order, John 3:16, and one testable facet per trait. It is the one
    /// definition of the charter, in the shape of <see cref="VirtueCatalog"/>, so a judgment, a gate or a
    /// command-line tool reads it instead of carrying its own copy.
    ///
    /// <para>
    /// A neighbor is any agent an action can affect, human or not, so the charter is judged against every
    /// named <see cref="Neighbor"/> (Luke 10:25-37). Verse text is the King James Version, public domain.
    /// </para>
    /// </summary>
    public static partial class ConscienceCharter
    {
        private static readonly IReadOnlyList<CharterFacet> Empty = Array.AsReadOnly(new CharterFacet[0]);

        /// <summary>Every verse of 1 Corinthians 13 (KJV), verses 1 to 13 in order.</summary>
        public static readonly IReadOnlyList<CharterVerse> FirstCorinthians13 = Array.AsReadOnly(new[]
        {
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 1, 0),
                "Though I speak with the tongues of men and of angels, and have not charity, I am become as sounding brass, or a tinkling cymbal."),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 2, 0),
                "And though I have the gift of prophecy, and understand all mysteries, and all knowledge; and though I have all faith, so that I could remove mountains, and have not charity, I am nothing."),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 3, 0),
                "And though I bestow all my goods to feed the poor, and though I give my body to be burned, and have not charity, it profiteth me nothing."),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 4, 0),
                "Charity suffereth long, and is kind; charity envieth not; charity vaunteth not itself, is not puffed up,"),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 5, 0),
                "Doth not behave itself unseemly, seeketh not her own, is not easily provoked, thinketh no evil;"),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 6, 0),
                "Rejoiceth not in iniquity, but rejoiceth in the truth;"),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 7, 0),
                "Beareth all things, believeth all things, hopeth all things, endureth all things."),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 8, 0),
                "Charity never faileth: but whether there be prophecies, they shall fail; whether there be tongues, they shall cease; whether there be knowledge, it shall vanish away."),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 9, 0),
                "For we know in part, and we prophesy in part."),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 10, 0),
                "But when that which is perfect is come, then that which is in part shall be done away."),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 11, 0),
                "When I was a child, I spake as a child, I understood as a child, I thought as a child: but when I became a man, I put away childish things."),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 12, 0),
                "For now we see through a glass, darkly; but then face to face: now I know in part; but then shall I know even as also I am known."),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 13, 0),
                "And now abideth faith, hope, charity, these three; but the greatest of these is charity."),
        });

        /// <summary>
        /// The order love, hope and faith abide in, with love the greatest, so love is the tie-breaker when
        /// values conflict (1 Corinthians 13:13).
        /// </summary>
        public static readonly IReadOnlyList<string> GreatestOrder =
            Array.AsReadOnly(new[] { "Love", "Hope", "Faith" });

        /// <summary>Love gives sacrificially for the good of the other (John 3:16).</summary>
        public static readonly CharterVerse John3_16 = new CharterVerse(
            new ScriptureReference(BibleBook.John, 3, 16, 0),
            "For God so loved the world, that he gave his only begotten Son, that whosoever believeth in him should not perish, but have everlasting life.");
        private static readonly Lazy<CharterData> Loaded = new Lazy<CharterData>(BuildData);

        /// <summary>
        /// The answer to "who is my neighbour?" (Luke 10:25-37): the neighbor is whoever is in front of you,
        /// even across hostile lines.
        /// </summary>
        public static readonly CharterVerse Luke10_25_37Summary = new CharterVerse(
            new ScriptureReference(BibleBook.Luke, 10, 29, 37),
            "And who is my neighbour? ... Which now of these three, thinkest thou, was neighbour unto him that fell among the thieves? ... He that shewed mercy on him.");

        /// <summary>The first and great commandment, and the second like it (Matthew 22:37-40).</summary>
        public static readonly CharterVerse Matthew22_37_40 = new CharterVerse(
            new ScriptureReference(BibleBook.Matthew, 22, 37, 40),
            "Jesus said unto him, Thou shalt love the Lord thy God with all thy heart, and with all thy soul, and with all thy mind. This is the first and great commandment. And the second is like unto it, Thou shalt love thy neighbour as thyself. On these two commandments hang all the law and the prophets.");

        /// <summary>
        /// The two tenets in the order the Lord gave them: love God first, then love your neighbor
        /// (Matthew 22:37-40).
        /// </summary>
        public static readonly IReadOnlyList<Tenet> TenetOrder =
            Array.AsReadOnly(new[] { Tenet.LoveGod, Tenet.LoveNeighbor });

        /// <summary>Every charter facet in id order.</summary>
        public static IReadOnlyList<CharterFacet> Facets => Loaded.Value.All;

        /// <summary>
        /// Gets the facets of one tenet, in id order.
        /// </summary>
        /// <param name="tenet">The tenet; <see cref="Tenet.Unknown"/> is rejected.</param>
        /// <returns>The facets; empty when the tenet has none.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown for an unknown tenet or <see cref="Tenet.Unknown"/>.</exception>
        public static IReadOnlyList<CharterFacet> ForTenet(Tenet tenet)
        {
            if (tenet == Tenet.Unknown || !Enum.IsDefined(typeof(Tenet), tenet))
            {
                throw new ArgumentOutOfRangeException(nameof(tenet), tenet, "A charter tenet is defined and not Unknown.");
            }

            IReadOnlyList<CharterFacet> all = Loaded.Value.All;
            List<CharterFacet> facets = new List<CharterFacet>();
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Tenet == tenet)
                {
                    facets.Add(all[i]);
                }
            }

            if (facets.Count == 0)
            {
                return Empty;
            }

            return facets.AsReadOnly();
        }

        /// <summary>
        /// Gets a charter facet by id.
        /// </summary>
        /// <param name="id">The id.</param>
        /// <returns>The facet.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the id is not catalogued, including <see cref="CharterFacetId.Unknown"/>.</exception>
        public static CharterFacet Get(CharterFacetId id)
        {
            if (!Loaded.Value.ById.TryGetValue(id, out CharterFacet? facet))
            {
                throw new KeyNotFoundException("No charter facet has id " + (uint)id + ".");
            }

            return facet;
        }

        private static CharterData BuildData()
        {
            List<CharterFacet> facets = BuildFacets();
            Dictionary<CharterFacetId, CharterFacet> byId = new Dictionary<CharterFacetId, CharterFacet>(facets.Count);
            foreach (CharterFacet facet in facets)
            {
                // A duplicate id is a bad edit, so it fails at type load, not silently.
                if (byId.ContainsKey(facet.Id))
                {
                    throw new InvalidOperationException("Two charter facets have id " + facet.Id + ".");
                }

                byId.Add(facet.Id, facet);
            }

            if (facets.Count != Enum.GetValues(typeof(CharterFacetId)).Length - 1)
            {
                throw new InvalidOperationException("Every CharterFacetId member except Unknown needs exactly one charter facet.");
            }

            return new CharterData(facets.AsReadOnly(), byId);
        }

        private sealed class CharterData
        {
            internal CharterData(IReadOnlyList<CharterFacet> facets, Dictionary<CharterFacetId, CharterFacet> byId)
            {
                All = facets;
                ById = byId;
            }

            internal IReadOnlyList<CharterFacet> All { get; }
            internal Dictionary<CharterFacetId, CharterFacet> ById { get; }
        }
    }
}
