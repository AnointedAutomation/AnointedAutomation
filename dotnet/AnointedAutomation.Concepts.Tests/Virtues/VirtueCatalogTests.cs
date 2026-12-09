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

        [Fact]
        public void Catalog_Has59Entries()
        {
            Assert.Equal(59, VirtueCatalog.All.Count);
            Assert.Equal(59, VirtueCatalog.All.Select(e => e.Id).Distinct().Count());
            Assert.Equal(59, Enum.GetValues<VirtueId>().Length);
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
        public void EveryVirtueConceptInTheAssembly_IsCatalogued()
        {
            foreach (MoralConcept concept in Creed.MoralConcepts())
            {
                if (string.Equals(Creed.KindOf(concept), "virtue", StringComparison.Ordinal))
                {
                    Assert.Contains(VirtueCatalog.All, entry => string.Equals(entry.Name, concept.Name, StringComparison.Ordinal));
                }
            }
        }

        [Fact]
        public void Concept_ReturnsOneSharedInstancePerId()
        {
            Assert.Same(VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.Compassion));
            Assert.Same(VirtueCatalog.Concept(VirtueId.SelfControl), VirtueCatalog.Concept(VirtueId.SelfControl));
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
        public void Get_ZeroOrMissingId_Throws()
        {
            Assert.Throws<KeyNotFoundException>(() => VirtueCatalog.Get(default));
            Assert.Throws<KeyNotFoundException>(() => VirtueCatalog.Get((VirtueId)9999u));
            Assert.Throws<KeyNotFoundException>(() => VirtueCatalog.Concept((VirtueId)9999u));
            Assert.False(VirtueCatalog.TryGet((VirtueId)9999u, out _));
        }

        [Fact]
        public void VirtueEntry_RejectsMissingScriptureCategoryOrId()
        {
            ScriptureReference genesis = new ScriptureReference(BibleBook.Genesis, 1, 1, 0);

            Assert.Throws<ArgumentException>(() => new VirtueEntry(VirtueId.Love, "x", VirtueCategory.FruitOfTheSpirit, string.Empty, string.Empty, string.Empty));
            Assert.Throws<ArgumentException>(() => new VirtueEntry(VirtueId.Love, "x", (VirtueCategory)0u, string.Empty, string.Empty, string.Empty, genesis));
            Assert.Throws<ArgumentException>(() => new VirtueEntry(default, "x", VirtueCategory.FruitOfTheSpirit, string.Empty, string.Empty, string.Empty, genesis));
            Assert.Throws<ArgumentException>(() => new VirtueEntry(VirtueId.Love, " ", VirtueCategory.FruitOfTheSpirit, string.Empty, string.Empty, string.Empty, genesis));
            Assert.Throws<ArgumentNullException>(() => new VirtueEntry(VirtueId.Love, "x", VirtueCategory.FruitOfTheSpirit, null!, string.Empty, string.Empty, genesis));
            Assert.Throws<ArgumentNullException>(() => new VirtueEntry(VirtueId.Love, "x", VirtueCategory.FruitOfTheSpirit, string.Empty, null!, string.Empty, genesis));
            Assert.Throws<ArgumentNullException>(() => new VirtueEntry(VirtueId.Love, "x", VirtueCategory.FruitOfTheSpirit, string.Empty, string.Empty, null!, genesis));
            Assert.Throws<ArgumentException>(() => new VirtueEntry(VirtueId.Love, "x", VirtueCategory.FruitOfTheSpirit, string.Empty, string.Empty, string.Empty, NullArgument.Of<ScriptureReference[]>()));
        }

        [Fact]
        public void Entry_ToString_IsTheName()
        {
            Assert.Equal("Compassion", VirtueCatalog.Get(VirtueId.Compassion).ToString());
            Assert.Equal("SelfControl", VirtueCatalog.Get(VirtueId.SelfControl).ToString());
        }
    }
}
