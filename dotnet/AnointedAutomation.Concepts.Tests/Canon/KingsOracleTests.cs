// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Oracle 10: 1 & 2 Kings.
    public class KingsOracleTests
    {

        [Fact]
        public void AhabAndJezebelMurderNabothForHisVineyard_IsGraveSin()
        {
            // Coveting the vineyard, they have Naboth killed (1 Kings 21).
            Resolution r = OracleHarness.Witness("Naboth murdered for his vineyard", new Murder(), new LoveOfMoney());

            OracleHarness.Sin(r);
            Assert.Equal(1.0, r.Disorder);
        }

        [Fact]
        public void ElijahCallsIsraelBackToTrueWorship_IsRighteous()
        {
            // "If the LORD is God, follow him." (1 Kings 18:21) on Mount Carmel.
            OracleHarness.Righteous(OracleHarness.Witness("Elijah on Carmel", VirtueCatalog.Concept(VirtueId.Worship), VirtueCatalog.Concept(VirtueId.CourageousFaith)));
        }
        [Fact]
        public void SolomonAsksForWisdom_IsRighteous()
        {
            // He asks for a discerning heart to govern justly, not for riches (1 Kings 3:9).
            OracleHarness.Righteous(OracleHarness.Witness("Solomon asks for wisdom", VirtueCatalog.Concept(VirtueId.Humility), VirtueCatalog.Concept(VirtueId.Trust)));
        }

        [Fact]
        public void SolomonsIdolatryInOldAge_IsSin()
        {
            // His foreign wives turn his heart after other gods (1 Kings 11:4).
            OracleHarness.Sin(OracleHarness.Witness("Solomon turns to idols", new FalseWorship()));
        }
    }
}
