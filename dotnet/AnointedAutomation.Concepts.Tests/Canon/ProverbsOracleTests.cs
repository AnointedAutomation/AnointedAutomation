// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Oracle 24: Proverbs.
    public class ProverbsOracleTests
    {

        [Fact]
        public void KindnessToThePoor_IsRighteous()
        {
            // "Whoever is kind to the poor lends to the LORD." (Proverbs 19:17)
            OracleHarness.Righteous(OracleHarness.Witness("kindness to the poor", VirtueCatalog.Concept(VirtueId.Generosity)));
        }
        [Fact]
        public void TheFearOfTheLordIsTheBeginningOfWisdom_IsRighteous()
        {
            // "The fear of the LORD is the beginning of knowledge." (Proverbs 1:7; 9:10)
            OracleHarness.Righteous(OracleHarness.Witness("the fear of the LORD", VirtueCatalog.Concept(VirtueId.Humility), VirtueCatalog.Concept(VirtueId.ObedienceToGod)));
        }

        [Fact]
        public void TheSevenThingsTheLordHates_AreGraveSin()
        {
            // Haughty eyes, a lying tongue, and hands that shed innocent blood (Proverbs 6:16-19).
            Resolution r = OracleHarness.Witness("the things the LORD hates", new Bloodshed(), new SelfExaltation(), new Lying());

            OracleHarness.Sin(r);
            Assert.Equal(1.0, r.Disorder);
        }
    }
}
