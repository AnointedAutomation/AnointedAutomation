// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using AnointedAutomation.Concepts;
using Xunit;

namespace AnointedAutomation.Concepts.Tests.Virtues
{
    public class NoUnknownVirtueEnumsTests
    {
        /// <summary>
        /// Proves neither virtue enum has an Unknown or None member and neither defines a zero value: a virtue is
        /// never unknown, so absence is expressed with a nullable VirtueId or VirtueCategory.
        /// </summary>
        [Fact]
        public void VirtueEnums_HaveNoUnknownOrNoneMember()
        {
            // Arrange
            string[] virtueIds = Enum.GetNames<VirtueId>();
            string[] categories = Enum.GetNames<VirtueCategory>();

            // Act and Assert
            Assert.DoesNotContain(virtueIds, name => name == "Unknown" || name == "None");
            Assert.DoesNotContain(categories, name => name == "Unknown" || name == "None");
            Assert.False(Enum.IsDefined(typeof(VirtueId), 0u));
            Assert.False(Enum.IsDefined(typeof(VirtueCategory), 0u));
        }

        /// <summary>
        /// Proves the nine fruit of the Spirit occupy the first nine ids in Galatians order.
        /// </summary>
        [Fact]
        public void FruitOfTheSpiritIds_AreTheFirstNine()
        {
            // Arrange
            VirtueId[] expected = { VirtueId.Love, VirtueId.Joy, VirtueId.Peace, VirtueId.Patience, VirtueId.Kindness, VirtueId.Goodness, VirtueId.Faithfulness, VirtueId.Gentleness, VirtueId.SelfControl };

            // Act
            VirtueId[] actual = VirtueCatalog.All.Take(9).Select(e => e.Id).ToArray();

            // Assert
            Assert.Equal(expected, actual);
            Assert.All(actual, id => Assert.Equal(VirtueCategory.FruitOfTheSpirit, VirtueCatalog.Get(id).Category));
        }
    }
}
