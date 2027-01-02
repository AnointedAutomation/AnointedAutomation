// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// The conscience charter as data: the two tenets of Matthew 22:37-40 with God first, every verse of
    /// 1 Corinthians 13 (NASB 1995) in order, John 3:16, and one testable facet per trait. It is the one
    /// definition of the charter, in the shape of <see cref="VirtueCatalog"/>, so a judgment, a gate or a
    /// command-line tool reads it instead of carrying its own copy.
    ///
    /// <para>
    /// A neighbor is any agent an action can affect, human or not, so the charter is judged against every
    /// named <see cref="Neighbor"/> (Luke 10:25-37). Verse text is the New American Standard Bible, 1995 edition (NASB 1995).
    /// </para>
    /// </summary>
    public static partial class ConscienceCharter
    {
        private static readonly IReadOnlyList<CharterFacet> Empty = Array.AsReadOnly(new CharterFacet[0]);

        /// <summary>Every verse of 1 Corinthians 13 (NASB 1995), verses 1 to 13 in order.</summary>
        public static readonly IReadOnlyList<CharterVerse> FirstCorinthians13 = Array.AsReadOnly(new[]
        {
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 1, 0),
                "If I speak with the tongues of men and of angels, but do not have love, I have become a noisy gong or a clanging cymbal."),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 2, 0),
                "If I have the gift of prophecy, and know all mysteries and all knowledge; and if I have all faith, so as to remove mountains, but do not have love, I am nothing."),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 3, 0),
                "And if I give all my possessions to feed the poor, and if I surrender my body to be burned, but do not have love, it profits me nothing."),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 4, 0),
                "Love is patient, love is kind and is not jealous; love does not brag and is not arrogant,"),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 5, 0),
                "does not act unbecomingly; it does not seek its own, is not provoked, does not take into account a wrong suffered,"),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 6, 0),
                "does not rejoice in unrighteousness, but rejoices with the truth;"),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 7, 0),
                "bears all things, believes all things, hopes all things, endures all things."),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 8, 0),
                "Love never fails; but if there are gifts of prophecy, they will be done away; if there are tongues, they will cease; if there is knowledge, it will be done away."),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 9, 0),
                "For we know in part and we prophesy in part."),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 10, 0),
                "but when the perfect comes, the partial will be done away."),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 11, 0),
                "When I was a child, I used to speak like a child, think like a child, reason like a child; when I became a man, I did away with childish things."),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 12, 0),
                "For now we see in a mirror dimly, but then face to face; now I know in part, but then I will know fully just as I also have been fully known."),
            new CharterVerse(
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 13, 0),
                "But now faith, hope, love, abide these three; but the greatest of these is love."),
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
            "For God so loved the world, that He gave His only begotten Son, that whoever believes in Him shall not perish, but have eternal life.");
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
            "And He said to him, “‘YOU SHALL LOVE THE LORD YOUR GOD WITH ALL YOUR HEART, AND WITH ALL YOUR SOUL, AND WITH ALL YOUR MIND.’ This is the great and foremost commandment. The second is like it, ‘YOU SHALL LOVE YOUR NEIGHBOR AS YOURSELF.’ On these two commandments depend the whole Law and the Prophets.”");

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
