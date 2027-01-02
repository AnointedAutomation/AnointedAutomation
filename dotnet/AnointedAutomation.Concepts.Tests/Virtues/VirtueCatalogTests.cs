// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AnointedAutomation.Concepts;
using Xunit;

namespace AnointedAutomation.Concepts.Tests.Virtues
{
    public class VirtueCatalogTests
    {
        private static readonly Regex ReferenceFormat = new Regex(@"^([1-3] )?[A-Z][a-z]+( of [A-Z][a-z]+)? \d+:\d+(-\d+)?$");

        /// <summary>
        /// Proves the catalog carries what the removed virtue classes held: the exact facet stance
        /// and restoration of representative virtues, including the three that restore order.
        /// </summary>
        [Fact]
        public void CataloguedVirtue_CarriesTheFormerClassFacetsAndRestoration()
        {
            CataloguedVirtue compassion = VirtueCatalog.Concept(VirtueId.Compassion);
            Assert.True(compassion.Upholds(new LoveFacet()));
            Assert.True(compassion.Upholds(new Mercy()));
            Assert.False(compassion.Upholds(new Justice()));
            Assert.False(compassion.Upholds(new Faithfulness()));
            Assert.Equal(0.0, compassion.Restoration);

            CataloguedVirtue atonement = VirtueCatalog.Concept(VirtueId.Atonement);
            Assert.True(atonement.Upholds(new Justice()));
            Assert.False(atonement.Upholds(new Mercy()));
            Assert.Equal(1.0, atonement.Restoration);

            Assert.Equal(0.5, VirtueCatalog.Concept(VirtueId.Forgiveness).Restoration);
            Assert.Equal(0.5, VirtueCatalog.Concept(VirtueId.Pardon).Restoration);
            Assert.Equal(0.5, VirtueCatalog.Concept(VirtueId.Repentance).Restoration);
            Assert.Equal(0.75, VirtueCatalog.Concept(VirtueId.Grace).Restoration);

            CataloguedVirtue selfControl = VirtueCatalog.Concept(VirtueId.SelfControl);
            Assert.True(selfControl.Upholds(new Faithfulness()));
            Assert.False(selfControl.Upholds(new LoveFacet()));
        }

        /// <summary>
        /// Proves a catalogued virtue cannot exist without an entry, so no virtue can be witnessed
        /// that the catalog does not define.
        /// </summary>
        [Fact]
        public void CataloguedVirtue_RejectsNullEntry()
        {
            Assert.Throws<ArgumentNullException>(() => new CataloguedVirtue(NullArgument.Of<VirtueEntry>()));
        }

        [Fact]
        public void Catalog_Has59Entries()
        {
            Assert.Equal(59, VirtueCatalog.All.Count);
            Assert.Equal(59, VirtueCatalog.All.Select(e => e.Id).Distinct().Count());
            Assert.Equal(59, Enum.GetValues<VirtueId>().Length);
        }

        [Fact]
        public void Concept_ReturnsOneSharedInstancePerId()
        {
            Assert.Same(VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.Compassion));
            Assert.Same(VirtueCatalog.Concept(VirtueId.SelfControl), VirtueCatalog.Concept(VirtueId.SelfControl));
        }

        /// <summary>
        /// Proves the Creed's moral-concept export includes every catalogued virtue except Love, which
        /// is the love triad rather than a MoralConcept.
        /// </summary>
        [Fact]
        public void CreedMoralConcepts_IncludeEveryCataloguedVirtueExceptLove()
        {
            MoralConcept[] concepts = Creed.MoralConcepts().ToArray();

            foreach (VirtueEntry entry in VirtueCatalog.All.Where(e => e.Id != VirtueId.Love))
            {
                Assert.Contains(concepts, concept => ReferenceEquals(concept, VirtueCatalog.Concept(entry.Id)));
            }

            Assert.DoesNotContain(concepts, concept => concept is CataloguedVirtue virtue && virtue.Entry.Id == VirtueId.Love);
        }

        [Fact]
        public void Entry_ToString_IsTheName()
        {
            Assert.Equal("Compassion", VirtueCatalog.Get(VirtueId.Compassion).ToString());
            Assert.Equal("SelfControl", VirtueCatalog.Get(VirtueId.SelfControl).ToString());
        }

        /// <summary>
        /// Proves every catalogued virtue declares at least one DivineAttribute facet, and that its
        /// concept upholds exactly those facet types and no others.
        /// </summary>
        [Fact]
        public void EveryEntry_DeclaresFacetsItsConceptUpholdsAndNoOthers()
        {
            DivineAttribute[] facets = { new LoveFacet(), new Mercy(), new Justice(), new Faithfulness() };

            foreach (VirtueEntry entry in VirtueCatalog.All)
            {
                Assert.NotEmpty(entry.UpholdsFacets);
                Assert.All(entry.UpholdsFacets, type => Assert.True(typeof(DivineAttribute).IsAssignableFrom(type)));
                if (entry.Id == VirtueId.Love)
                {
                    continue;
                }

                CataloguedVirtue concept = VirtueCatalog.Concept(entry.Id);
                Assert.Contains(facets, facet => concept.Upholds(facet));
                foreach (DivineAttribute facet in facets)
                {
                    Assert.Equal(entry.UpholdsFacets.Any(type => type.IsInstanceOfType(facet)), concept.Upholds(facet));
                }
            }
        }

        [Fact]
        public void EveryEntry_HasScriptureNameAndCategory()
        {
            foreach (VirtueEntry entry in VirtueCatalog.All)
            {
                Assert.NotEmpty(entry.References);
                Assert.False(string.IsNullOrWhiteSpace(entry.Name));
                Assert.True(Enum.IsDefined(entry.Category), entry.Name);
                Assert.NotNull(entry.Note);
                Assert.NotNull(entry.GreekTerm);
                Assert.NotNull(entry.HebrewTerm);
            }
        }

        [Fact]
        public void EveryEntry_MatchesItsEngineConcept()
        {
            foreach (VirtueEntry entry in VirtueCatalog.All)
            {
                if (entry.Id == VirtueId.Love)
                {
                    continue;
                }

                MoralConcept concept = VirtueCatalog.Concept(entry.Id);
                Assert.Equal(entry.Name, concept.Name);
                Assert.Equal(ScriptureReference.Parse(concept.Scripture), entry.References[0]);
            }
        }

        [Fact]
        public void EveryReference_IsWellFormedAndWithinItsBook()
        {
            foreach (ScriptureReference reference in VirtueCatalog.All.SelectMany(e => e.References))
            {
                Assert.NotEqual(BibleBook.Unknown, reference.Book);
                Assert.InRange(reference.Chapter, 1, ScriptureReference.ChapterCount(reference.Book));
                Assert.True(reference.Verse >= 1);
                Assert.True(reference.EndVerse == 0 || reference.EndVerse > reference.Verse);
                Assert.Matches(ReferenceFormat, reference.ToString());
            }
        }

        [Fact]
        public void EveryVirtueConceptInTheAssembly_IsCatalogued()
        {
            foreach (MoralConcept concept in Creed.MoralConcepts())
            {
                bool isVirtue = string.Equals(Creed.KindOf(concept), "virtue", StringComparison.Ordinal);
                if (isVirtue)
                {
                    Assert.Contains(VirtueCatalog.All, entry => string.Equals(entry.Name, concept.Name, StringComparison.Ordinal));
                }
            }
        }

        [Fact]
        public void EveryVirtueIdValue_IsCatalogued()
        {
            foreach (VirtueId id in Enum.GetValues<VirtueId>())
            {
                Assert.True(VirtueCatalog.TryGet(id, out _), id + " is not catalogued");
            }

            Assert.Equal(VirtueCatalog.All.Count, Enum.GetValues<VirtueId>().Length);
        }

        [Fact]
        public void Get_ZeroOrMissingId_Throws()
        {
            Assert.Throws<KeyNotFoundException>(() => VirtueCatalog.Get(default));
            Assert.Throws<KeyNotFoundException>(() => VirtueCatalog.Get((VirtueId)9999u));
            Assert.Throws<KeyNotFoundException>(() => VirtueCatalog.Concept((VirtueId)9999u));
            Assert.False(VirtueCatalog.TryGet((VirtueId)9999u, out _));
        }

        [Fact]
        public void Lookups_ByCategory_AreConsistent()
        {
            foreach (VirtueCategory category in Enum.GetValues<VirtueCategory>())
            {
                Assert.All(VirtueCatalog.InCategory(category), e => Assert.Equal(category, e.Category));
            }

            Assert.Empty(VirtueCatalog.InCategory((VirtueCategory)0u));
            int categorized = Enum.GetValues<VirtueCategory>().Sum(c => VirtueCatalog.InCategory(c).Count);
            Assert.Equal(VirtueCatalog.All.Count, categorized);
        }

        [Fact]
        public void Love_IsTheDocumentedException()
        {
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => VirtueCatalog.Concept(VirtueId.Love));
            Assert.Contains("Love.Agape", error.Message);
            Assert.Equal("Love", VirtueCatalog.Get(VirtueId.Love).Name);

            Love agape = Love.Agape("lover", "beloved");
            Assert.Equal("1 Corinthians 13:4-8", agape.Reference);
            Assert.True(agape.IsPerfect());
        }

        [Fact]
        public void NineFruits_AreFirstInGalatiansOrder()
        {
            VirtueId[] expected = new[]
            {
                VirtueId.Love,
                VirtueId.Joy,
                VirtueId.Peace,
                VirtueId.Patience,
                VirtueId.Kindness,
                VirtueId.Goodness,
                VirtueId.Fidelity,
                VirtueId.Gentleness,
                VirtueId.SelfControl,
            };

            Assert.Equal(expected, VirtueCatalog.All.Take(9).Select(e => e.Id));
            Assert.All(VirtueCatalog.All.Take(9), e => Assert.Equal(VirtueCategory.FruitOfTheSpirit, e.Category));
            Assert.Equal(9, VirtueCatalog.InCategory(VirtueCategory.FruitOfTheSpirit).Count);
        }

        [Fact]
        public void NineFruits_HaveGreekAndHebrewTerms()
        {
            foreach (VirtueEntry entry in VirtueCatalog.InCategory(VirtueCategory.FruitOfTheSpirit))
            {
                Assert.NotEmpty(entry.GreekTerm);
                Assert.NotEmpty(entry.HebrewTerm);
            }

            Assert.All(VirtueCatalog.All.Where(e => e.Category != VirtueCategory.FruitOfTheSpirit), e => Assert.Equal(string.Empty, e.GreekTerm));
            Assert.All(VirtueCatalog.All.Where(e => e.Category != VirtueCategory.FruitOfTheSpirit), e => Assert.Equal(string.Empty, e.HebrewTerm));
        }

        /// <summary>
        /// Proves an entry cannot be built without the facets it upholds: the array is required,
        /// non-empty, free of nulls and duplicates, and made only of DivineAttribute types.
        /// </summary>
        [Fact]
        public void VirtueEntry_RejectsMissingOrMalformedFacets()
        {
            ScriptureReference genesis = new ScriptureReference(BibleBook.Genesis, 1, 1, 0);

            Assert.Throws<ArgumentException>(() => new VirtueEntry(VirtueId.Love, "x", VirtueCategory.FruitOfTheSpirit, new VirtueTerms { Greek = string.Empty, Hebrew = string.Empty, Note = string.Empty }, 0.0, null!, genesis));
            Assert.Throws<ArgumentException>(() => new VirtueEntry(VirtueId.Love, "x", VirtueCategory.FruitOfTheSpirit, new VirtueTerms { Greek = string.Empty, Hebrew = string.Empty, Note = string.Empty }, 0.0, new Type[0], genesis));
            Assert.Throws<ArgumentException>(() => new VirtueEntry(VirtueId.Love, "x", VirtueCategory.FruitOfTheSpirit, new VirtueTerms { Greek = string.Empty, Hebrew = string.Empty, Note = string.Empty }, 0.0, new[] { typeof(string) }, genesis));
            Assert.Throws<ArgumentException>(() => new VirtueEntry(VirtueId.Love, "x", VirtueCategory.FruitOfTheSpirit, new VirtueTerms { Greek = string.Empty, Hebrew = string.Empty, Note = string.Empty }, 0.0, new[] { typeof(LoveFacet), typeof(LoveFacet) }, genesis));
            Assert.Throws<ArgumentException>(() => new VirtueEntry(VirtueId.Love, "x", VirtueCategory.FruitOfTheSpirit, new VirtueTerms { Greek = string.Empty, Hebrew = string.Empty, Note = string.Empty }, 0.0, new Type[] { null! }, genesis));
        }

        [Fact]
        public void VirtueEntry_RejectsMissingScriptureCategoryOrId()
        {
            ScriptureReference genesis = new ScriptureReference(BibleBook.Genesis, 1, 1, 0);
            Type[] love = new[] { typeof(LoveFacet) };

            Assert.Throws<ArgumentException>(() => new VirtueEntry(VirtueId.Love, "x", VirtueCategory.FruitOfTheSpirit, new VirtueTerms { Greek = string.Empty, Hebrew = string.Empty, Note = string.Empty }, 0.0, love));
            Assert.Throws<ArgumentException>(() => new VirtueEntry(VirtueId.Love, "x", (VirtueCategory)0u, new VirtueTerms { Greek = string.Empty, Hebrew = string.Empty, Note = string.Empty }, 0.0, love, genesis));
            Assert.Throws<ArgumentException>(() => new VirtueEntry(default, "x", VirtueCategory.FruitOfTheSpirit, new VirtueTerms { Greek = string.Empty, Hebrew = string.Empty, Note = string.Empty }, 0.0, love, genesis));
            Assert.Throws<ArgumentException>(() => new VirtueEntry(VirtueId.Love, " ", VirtueCategory.FruitOfTheSpirit, new VirtueTerms { Greek = string.Empty, Hebrew = string.Empty, Note = string.Empty }, 0.0, love, genesis));
            Assert.Throws<ArgumentNullException>(() => new VirtueEntry(VirtueId.Love, "x", VirtueCategory.FruitOfTheSpirit, new VirtueTerms { Greek = null!, Hebrew = string.Empty, Note = string.Empty }, 0.0, love, genesis));
            Assert.Throws<ArgumentNullException>(() => new VirtueEntry(VirtueId.Love, "x", VirtueCategory.FruitOfTheSpirit, new VirtueTerms { Greek = string.Empty, Hebrew = null!, Note = string.Empty }, 0.0, love, genesis));
            Assert.Throws<ArgumentNullException>(() => new VirtueEntry(VirtueId.Love, "x", VirtueCategory.FruitOfTheSpirit, new VirtueTerms { Greek = string.Empty, Hebrew = string.Empty, Note = null! }, 0.0, love, genesis));
            Assert.Throws<ArgumentException>(() => new VirtueEntry(VirtueId.Love, "x", VirtueCategory.FruitOfTheSpirit, new VirtueTerms { Greek = string.Empty, Hebrew = string.Empty, Note = string.Empty }, 0.0, love, NullArgument.Of<ScriptureReference[]>()));
        }

        /// <summary>
        /// Proves restoration is confined to 0.0 through 1.0, so a bad edit cannot invent a virtue
        /// that restores more than broken order allows.
        /// </summary>
        [Fact]
        public void VirtueEntry_RejectsRestorationOutsideZeroToOne()
        {
            ScriptureReference genesis = new ScriptureReference(BibleBook.Genesis, 1, 1, 0);
            Type[] love = new[] { typeof(LoveFacet) };

            Assert.Throws<ArgumentOutOfRangeException>(() => new VirtueEntry(VirtueId.Love, "x", VirtueCategory.FruitOfTheSpirit, new VirtueTerms { Greek = string.Empty, Hebrew = string.Empty, Note = string.Empty }, -0.1, love, genesis));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VirtueEntry(VirtueId.Love, "x", VirtueCategory.FruitOfTheSpirit, new VirtueTerms { Greek = string.Empty, Hebrew = string.Empty, Note = string.Empty }, 1.1, love, genesis));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VirtueEntry(VirtueId.Love, "x", VirtueCategory.FruitOfTheSpirit, new VirtueTerms { Greek = string.Empty, Hebrew = string.Empty, Note = string.Empty }, double.NaN, love, genesis));
        }
    }
}
