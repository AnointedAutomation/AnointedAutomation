// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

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
        /// Proves the catalogue holds every VirtueId exactly once, numbered without gaps, so an id can never be missed.
        /// </summary>
        [Fact]
        public void Catalog_HasEveryVirtueIdOnce_NumberedWithoutGaps()
        {
            // Arrange
            VirtueId[] ids = Enum.GetValues<VirtueId>();

            // Act
            List<int> numbers = VirtueCatalog.All.Select(e => e.DocumentNumber).ToList();

            // Assert
            Assert.Equal(ids.Length, VirtueCatalog.All.Count);
            Assert.Equal(ids.Length, VirtueCatalog.All.Select(e => e.Id).Distinct().Count());
            Assert.Equal(Enumerable.Range(1, ids.Length), numbers.OrderBy(n => n));
        }

        /// <summary>
        /// Proves every VirtueId member is catalogued, so no enum value dangles without an entry.
        /// </summary>
        [Fact]
        public void EveryVirtueIdValue_IsCatalogued()
        {
            // Arrange
            VirtueId[] ids = Enum.GetValues<VirtueId>();

            // Act and Assert
            foreach (VirtueId id in ids)
            {
                Assert.True(VirtueCatalog.TryGet(id, out VirtueEntry? entry), id + " is not catalogued");
                Assert.NotNull(entry);
            }
        }

        /// <summary>
        /// Proves every entry has a name, defined category, Greek and Hebrew terms, a note and a valid Scripture reference.
        /// </summary>
        [Fact]
        public void EveryEntry_HasNameTermsCategoryNoteAndScripture()
        {
            // Arrange and Act
            foreach (VirtueEntry entry in VirtueCatalog.All)
            {
                // Assert
                Assert.False(string.IsNullOrWhiteSpace(entry.Name));
                Assert.True(Enum.IsDefined(typeof(VirtueCategory), entry.Category), entry.Name + " has an undefined category");
                Assert.False(string.IsNullOrWhiteSpace(entry.Greek));
                Assert.False(string.IsNullOrWhiteSpace(entry.Hebrew));
                Assert.NotNull(entry.Note);
                Assert.NotEmpty(entry.References);
                foreach (ScriptureReference reference in entry.References)
                {
                    Assert.Matches(ReferenceFormat, reference.ToString());
                }
            }
        }

        /// <summary>
        /// Proves the fruit of the Spirit are the nine of Galatians 5:22-23, in that order, under the fruit category.
        /// </summary>
        [Fact]
        public void FruitOfTheSpirit_IsTheNineInGalatiansOrder()
        {
            // Arrange
            string[] expected = { "Love", "Joy", "Peace", "Patience", "Kindness", "Goodness", "Faithfulness", "Gentleness", "SelfControl" };

            // Act
            IReadOnlyList<VirtueEntry> fruit = VirtueCatalog.FruitsOfTheSpirit();

            // Assert
            Assert.Equal(expected, fruit.Select(e => e.Name));
            foreach (VirtueEntry entry in fruit)
            {
                Assert.Equal(VirtueCategory.FruitOfTheSpirit, entry.Category);
                Assert.StartsWith("Galatians 5:2", entry.Scripture, StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// Proves an id that is not catalogued throws instead of returning a default entry.
        /// </summary>
        [Fact]
        public void Get_UncataloguedId_Throws()
        {
            // Arrange
            VirtueId missing = (VirtueId)0u;

            // Act and Assert
            Assert.Throws<KeyNotFoundException>(() => VirtueCatalog.Get(missing));
            Assert.False(VirtueCatalog.TryGet(missing, out _));
        }

        /// <summary>
        /// Proves Concept returns one shared instance per id, so witnesses of the same virtue share its behavior.
        /// </summary>
        [Fact]
        public void Concept_ReturnsOneSharedInstancePerId()
        {
            // Arrange and Act
            foreach (VirtueId id in Enum.GetValues<VirtueId>())
            {
                MoralConcept first = VirtueCatalog.Concept(id);
                MoralConcept second = VirtueCatalog.Concept(id);

                // Assert
                Assert.Same(first, second);
            }
        }

        /// <summary>
        /// Proves a virtue with a hand-written class keeps that richer concept through the catalogue.
        /// </summary>
        [Fact]
        public void Concept_HandWrittenVirtue_ReturnsItsOwnClass()
        {
            // Arrange and Act
            MoralConcept compassion = VirtueCatalog.Concept(VirtueId.Compassion);
            MoralConcept patience = VirtueCatalog.Concept(VirtueId.Patience);

            // Assert
            Assert.IsType<Compassion>(compassion);
            Assert.IsType<Patience>(patience);
        }

        /// <summary>
        /// Proves a fruit of the Spirit without a hand-written class is served as a catalogued concept.
        /// </summary>
        [Fact]
        public void Concept_FruitWithoutAClass_IsACataloguedVirtue()
        {
            // Arrange and Act
            MoralConcept love = VirtueCatalog.Concept(VirtueId.Love);

            // Assert
            CataloguedVirtue catalogued = Assert.IsType<CataloguedVirtue>(love);
            Assert.Equal(VirtueId.Love, catalogued.Entry.Id);
            Assert.Equal("Galatians 5:22-23", catalogued.Scripture);
        }

        /// <summary>
        /// Proves the folded virtue classes take their name and Scripture from the catalogue, so there is one source.
        /// </summary>
        [Fact]
        public void FoldedVirtueClasses_ReadNameAndScriptureFromTheCatalog()
        {
            // Arrange and Act
            Kindness kindness = new Kindness();
            Patience patience = new Patience();
            Humility humility = new Humility();

            // Assert
            Assert.Equal(VirtueCatalog.Get(VirtueId.Kindness).Name, kindness.Name);
            Assert.Equal(VirtueCatalog.Get(VirtueId.Kindness).Scripture, kindness.Scripture);
            Assert.Equal("Galatians 5:22-23", kindness.Scripture);
            Assert.Equal(VirtueCatalog.Get(VirtueId.Patience).Scripture, patience.Scripture);
            Assert.Equal(VirtueCatalog.Get(VirtueId.Humility).Scripture, humility.Scripture);
            Assert.Equal("Micah 6:8", humility.Scripture);
        }

        /// <summary>
        /// Proves InCategory returns only the entries of the requested category.
        /// </summary>
        [Fact]
        public void InCategory_ReturnsOnlyThatCategory()
        {
            // Arrange and Act
            IReadOnlyList<VirtueEntry> justice = VirtueCatalog.InCategory(VirtueCategory.JusticeAndMercy);
            IReadOnlyList<VirtueEntry> none = VirtueCatalog.InCategory((VirtueCategory)99u);

            // Assert
            Assert.NotEmpty(justice);
            Assert.All(justice, entry => Assert.Equal(VirtueCategory.JusticeAndMercy, entry.Category));
            Assert.Empty(none);
        }
    }
}
