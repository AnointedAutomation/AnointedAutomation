// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using AnointedAutomation.Concepts;
using Xunit;

namespace AnointedAutomation.Concepts.Tests.Virtues
{
    public class VirtueSinMappingTests
    {
        /// <summary>
        /// Proves every catalogued sin names at least one opposing virtue, so no sin is left without a remedy.
        /// </summary>
        [Fact]
        public void EveryCataloguedSin_HasAtLeastOneOpposingVirtue()
        {
            // Arrange and Act
            foreach (SinEntry sin in SinCatalog.All)
            {
                if (sin.IsOmitted)
                {
                    continue;
                }

                IReadOnlyList<VirtueId> virtues = VirtueCatalog.Opposing(sin.Id);

                // Assert
                Assert.NotEmpty(virtues);
                foreach (VirtueId virtue in virtues)
                {
                    Assert.True(Enum.IsDefined(typeof(VirtueId), virtue), sin.Name + " names an uncatalogued virtue");
                }
            }
        }

        /// <summary>
        /// Proves the omitted placeholder, which is not a sin, names no opposing virtue.
        /// </summary>
        [Fact]
        public void OmittedPlaceholder_HasNoOpposingVirtue()
        {
            // Arrange
            SinEntry omitted = SinCatalog.All.Single(e => e.IsOmitted);

            // Act
            IReadOnlyList<VirtueId> virtues = VirtueCatalog.Opposing(omitted.Id);

            // Assert
            Assert.Empty(virtues);
        }

        /// <summary>
        /// Proves every sin category has a category-wide opposition, which is what answers an unlisted sin.
        /// </summary>
        [Fact]
        public void EverySinCategory_HasOpposingVirtues()
        {
            // Arrange and Act
            foreach (SinCategory category in Enum.GetValues<SinCategory>())
            {
                IReadOnlyList<VirtueId> virtues = VirtueCatalog.Opposing(category);

                // Assert
                Assert.NotEmpty(virtues);
                Assert.All(virtues, virtue => Assert.True(Enum.IsDefined(typeof(VirtueId), virtue)));
            }
        }

        /// <summary>
        /// Proves the catalogue's own opposition overrides the category default for a sin that has one.
        /// </summary>
        [Fact]
        public void Opposing_Abortion_NamesProtectionAndDefendingTheWeak()
        {
            // Arrange and Act
            IReadOnlyList<VirtueId> virtues = VirtueCatalog.Opposing(SinId.Abortion);

            // Assert
            Assert.Contains(VirtueId.Protection, virtues);
            Assert.Contains(VirtueId.DefendingTheWeak, virtues);
            Assert.Equal(VirtueCatalog.Opposing(SinId.Abortion), virtues);
            Assert.NotEqual(VirtueCatalog.Opposing(SinId.NotAbstainingFromAllAppearanceOfEvil), virtues);
        }

        /// <summary>
        /// Proves a theft is answered by generosity rather than only by its category default.
        /// </summary>
        [Fact]
        public void Opposing_Stealing_NamesGenerosity()
        {
            // Act
            IReadOnlyList<VirtueId> virtues = VirtueCatalog.Opposing(SinId.Stealing);

            // Assert
            Assert.Contains(VirtueId.Generosity, virtues);
            Assert.Contains(VirtueId.Trustworthiness, virtues);
        }

        /// <summary>
        /// Proves the inverse lookup returns the sins that name a virtue, including category-derived ones.
        /// </summary>
        [Fact]
        public void SinsOpposing_ReturnsTheSinsThatNameTheVirtue()
        {
            // Act
            IReadOnlyList<SinEntry> protectedByProtection = VirtueCatalog.SinsOpposing(VirtueId.Protection);
            IReadOnlyList<SinEntry> opposedByLove = VirtueCatalog.SinsOpposing(VirtueId.Love);

            // Assert
            Assert.Contains(protectedByProtection, entry => entry.Id == SinId.Abortion);
            Assert.NotEmpty(opposedByLove);
            Assert.All(opposedByLove, entry => Assert.False(entry.IsOmitted));
            Assert.All(opposedByLove, entry => Assert.Contains(VirtueId.Love, VirtueCatalog.Opposing(entry.Id)));
        }

        /// <summary>
        /// Proves an uncatalogued sin or virtue id throws instead of answering with an empty list.
        /// </summary>
        [Fact]
        public void Opposing_UncataloguedIds_Throw()
        {
            // Act and Assert
            Assert.Throws<KeyNotFoundException>(() => VirtueCatalog.Opposing((SinId)0u));
            Assert.Throws<KeyNotFoundException>(() => VirtueCatalog.SinsOpposing((VirtueId)0u));
            Assert.Throws<KeyNotFoundException>(() => VirtueCatalog.Opposing((SinCategory)99u));
        }
    }
}
