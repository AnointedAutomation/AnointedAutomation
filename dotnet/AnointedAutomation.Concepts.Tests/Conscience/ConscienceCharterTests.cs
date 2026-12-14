// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;
using AnointedAutomation.Concepts;
using AnointedAutomation.Concepts.Conscience;
using Xunit;

namespace AnointedAutomation.Concepts.Tests
{
    /// <summary>
    /// Proves the conscience charter of issue #911: the two tenets with God first, all thirteen verses of
    /// 1 Corinthians 13 in order, and one testable facet per trait, each citing its verse and naming the
    /// existing <see cref="Love"/> member, virtues and sins it maps to.
    /// </summary>
    public sealed class ConscienceCharterTests
    {
        private static readonly CharterFacetId[] Verse4To7Traits =
        {
            CharterFacetId.SuffersLong,
            CharterFacetId.IsKind,
            CharterFacetId.EnviesNot,
            CharterFacetId.VauntsNotItself,
            CharterFacetId.NotPuffedUp,
            CharterFacetId.BehavesSeemly,
            CharterFacetId.SeeksNotHerOwn,
            CharterFacetId.NotEasilyProvoked,
            CharterFacetId.ThinksNoEvil,
            CharterFacetId.RejoicesNotInIniquity,
            CharterFacetId.RejoicesInTheTruth,
            CharterFacetId.BearsAllThings,
            CharterFacetId.BelievesAllThings,
            CharterFacetId.HopesAllThings,
            CharterFacetId.EnduresAllThings,
        };

        /// <summary>Every trait of 1 Corinthians 13:4-7 is a facet, so an agent can test each one.</summary>
        [Fact]
        public void Facets_EveryVerse4To7Trait_Exists()
        {
            List<CharterFacetId> present = new List<CharterFacetId>();
            for (int i = 0; i < ConscienceCharter.Facets.Count; i++)
            {
                present.Add(ConscienceCharter.Facets[i].Id);
            }

            Assert.Equal(15, Verse4To7Traits.Length);
            for (int i = 0; i < Verse4To7Traits.Length; i++)
            {
                Assert.Contains(Verse4To7Traits[i], present);
            }
        }

        /// <summary>Every facet upholds at least one virtue, and every named virtue is in the catalog.</summary>
        [Fact]
        public void Facets_EveryFacet_MapsToAtLeastOneVirtue()
        {
            Assert.NotEmpty(ConscienceCharter.Facets);
            for (int i = 0; i < ConscienceCharter.Facets.Count; i++)
            {
                CharterFacet facet = ConscienceCharter.Facets[i];
                Assert.True(facet.Virtues.Count > 0, facet.Id + " has no virtue.");
                for (int j = 0; j < facet.Virtues.Count; j++)
                {
                    Assert.True(VirtueCatalog.TryGet(facet.Virtues[j], out _), facet.Id + " names a virtue that is not catalogued.");
                }
            }
        }

        /// <summary>Each 13:4-7 trait cites the 1 Corinthians 13 verse it comes from.</summary>
        [Fact]
        public void Facets_Verse4To7Traits_CiteTheirVerse()
        {
            Dictionary<CharterFacetId, int> expected = new Dictionary<CharterFacetId, int>
            {
                { CharterFacetId.SuffersLong, 4 },
                { CharterFacetId.IsKind, 4 },
                { CharterFacetId.EnviesNot, 4 },
                { CharterFacetId.VauntsNotItself, 4 },
                { CharterFacetId.NotPuffedUp, 4 },
                { CharterFacetId.BehavesSeemly, 5 },
                { CharterFacetId.SeeksNotHerOwn, 5 },
                { CharterFacetId.NotEasilyProvoked, 5 },
                { CharterFacetId.ThinksNoEvil, 5 },
                { CharterFacetId.RejoicesNotInIniquity, 6 },
                { CharterFacetId.RejoicesInTheTruth, 6 },
                { CharterFacetId.BearsAllThings, 7 },
                { CharterFacetId.BelievesAllThings, 7 },
                { CharterFacetId.HopesAllThings, 7 },
                { CharterFacetId.EnduresAllThings, 7 },
            };

            foreach (KeyValuePair<CharterFacetId, int> pair in expected)
            {
                ScriptureReference verse = ConscienceCharter.Get(pair.Key).Verse;
                Assert.Equal(BibleBook.FirstCorinthians, verse.Book);
                Assert.Equal(13, verse.Chapter);
                Assert.Equal(pair.Value, verse.Verse);
            }
        }

        /// <summary>A facet that names a love member names a real property of <see cref="Love"/>.</summary>
        [Fact]
        public void Facets_LoveMember_NamesARealLoveProperty()
        {
            int named = 0;
            for (int i = 0; i < ConscienceCharter.Facets.Count; i++)
            {
                CharterFacet facet = ConscienceCharter.Facets[i];
                if (facet.LoveMember == null)
                {
                    continue;
                }

                named++;
                Assert.NotNull(typeof(Love).GetProperty(facet.LoveMember));
            }

            Assert.Equal(15, named);
        }

        /// <summary>Every sin a facet opposes is in the sin catalog, so the map never drifts.</summary>
        [Fact]
        public void Facets_EverySin_ExistsInSinCatalog()
        {
            for (int i = 0; i < ConscienceCharter.Facets.Count; i++)
            {
                CharterFacet facet = ConscienceCharter.Facets[i];
                for (int j = 0; j < facet.Sins.Count; j++)
                {
                    Assert.True(SinCatalog.TryGet(facet.Sins[j], out _), facet.Id + " names a sin that is not catalogued.");
                }
            }
        }

        /// <summary>The charter holds all thirteen verses of 1 Corinthians 13, in order, ending on love greatest.</summary>
        [Fact]
        public void FirstCorinthians13_HasAllThirteenVerses_InOrder()
        {
            Assert.Equal(13, ConscienceCharter.FirstCorinthians13.Count);
            for (int i = 0; i < ConscienceCharter.FirstCorinthians13.Count; i++)
            {
                ScriptureReference reference = ConscienceCharter.FirstCorinthians13[i].Reference;
                Assert.Equal(BibleBook.FirstCorinthians, reference.Book);
                Assert.Equal(13, reference.Chapter);
                Assert.Equal(i + 1, reference.Verse);
                Assert.False(string.IsNullOrWhiteSpace(ConscienceCharter.FirstCorinthians13[i].Text));
            }

            Assert.EndsWith("the greatest of these is charity.", ConscienceCharter.FirstCorinthians13[12].Text, StringComparison.Ordinal);
        }

        /// <summary>God comes first: the first tenet is love God, the second love neighbor.</summary>
        [Fact]
        public void TenetOrder_LoveGodFirst()
        {
            Assert.Equal(2, ConscienceCharter.TenetOrder.Count);
            Assert.Equal(Tenet.LoveGod, ConscienceCharter.TenetOrder[0]);
            Assert.Equal(Tenet.LoveNeighbor, ConscienceCharter.TenetOrder[1]);
            Assert.Equal("Love", ConscienceCharter.GreatestOrder[0]);
        }

        /// <summary>An unknown or unset id is refused, so a caller cannot read a facet that does not exist.</summary>
        [Fact]
        public void Get_UnknownId_Throws()
        {
            Assert.Throws<KeyNotFoundException>(() => ConscienceCharter.Get(CharterFacetId.Unknown));
            Assert.Throws<KeyNotFoundException>(() => ConscienceCharter.Get((CharterFacetId)999));
        }

        /// <summary>Every id except Unknown has one facet, so the catalog cannot silently lose an entry.</summary>
        [Fact]
        public void Facets_EveryId_IsCatalogued()
        {
            uint[] values = (uint[])Enum.GetValues(typeof(CharterFacetId));
            Assert.Equal(values.Length - 1, ConscienceCharter.Facets.Count);
            for (int i = 0; i < ConscienceCharter.Facets.Count; i++)
            {
                Assert.Equal((CharterFacetId)(i + 1), ConscienceCharter.Facets[i].Id);
            }
        }

        /// <summary>The two tenets split the facets between them, and both tenet queries are non-empty.</summary>
        [Fact]
        public void ForTenet_SplitsEveryFacet()
        {
            int total = ConscienceCharter.ForTenet(Tenet.LoveGod).Count + ConscienceCharter.ForTenet(Tenet.LoveNeighbor).Count;

            Assert.NotEmpty(ConscienceCharter.ForTenet(Tenet.LoveGod));
            Assert.NotEmpty(ConscienceCharter.ForTenet(Tenet.LoveNeighbor));
            Assert.Equal(ConscienceCharter.Facets.Count, total);
        }

        /// <summary>The creed JSON carries the charter, its tenets and its facets.</summary>
        [Fact]
        public void Creed_ToJson_ContainsConscienceCharter()
        {
            string json = Creed.ToJson();

            Assert.Contains("\"conscienceCharter\"", json, StringComparison.Ordinal);
            Assert.Contains("\"tenetOrder\"", json, StringComparison.Ordinal);
            Assert.Contains("\"LoveGod\"", json, StringComparison.Ordinal);
            Assert.Contains("RejoicesInTheTruth", json, StringComparison.Ordinal);
            Assert.Contains("Is it honest, with nothing false or hidden?", json, StringComparison.Ordinal);
        }

        /// <summary>The creed prompt carries a conscience charter section with a question per facet.</summary>
        [Fact]
        public void Creed_ToPrompt_ContainsConscienceSection()
        {
            string prompt = Creed.ToPrompt();

            Assert.Contains("## Conscience charter", prompt, StringComparison.Ordinal);
            Assert.Contains("LoveGod", prompt, StringComparison.Ordinal);
            Assert.Contains("Does it give for the good of the other, even at our cost?", prompt, StringComparison.Ordinal);
        }
    }
}
