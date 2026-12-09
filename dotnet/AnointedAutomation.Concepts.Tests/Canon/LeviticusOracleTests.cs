// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Oracle 03: Leviticus.
    public class LeviticusOracleTests
    {
        [Fact]
        public void TheAtoningSacrifice_OfferedRightly_IsRighteous()
        {
            // The sin offering points to atonement; offered in faith it is right worship (Leviticus 16-17).
            OracleHarness.Righteous(OracleHarness.Witness("the sin offering", VirtueCatalog.Concept(VirtueId.Atonement), VirtueCatalog.Concept(VirtueId.Worship)));
        }

        [Fact]
        public void ChildSacrifice_IsGraveSin()
        {
            // "Do not give any of your children to be sacrificed to Molek." (Leviticus 18:21)
            OracleHarness.Sin(OracleHarness.Witness("child sacrifice to Molek", new ChildSacrifice(), new Bloodshed()));
        }

        [Fact]
        public void TheLawProtectsTheVulnerable_IsRighteous()
        {
            // The law that forbids it shields the child (Leviticus 18-20).
            OracleHarness.Righteous(OracleHarness.Witness("the child protected", VirtueCatalog.Concept(VirtueId.HonoringTheVulnerable), VirtueCatalog.Concept(VirtueId.Protection)));
        }

        [Fact]
        public void JusticeAndProvisionForThePoor_IsRighteous()
        {
            // Gleaning left for the poor and the foreigner; no partiality (Leviticus 19:9-15).
            OracleHarness.Righteous(OracleHarness.Witness("gleaning for the poor", VirtueCatalog.Concept(VirtueId.Generosity), VirtueCatalog.Concept(VirtueId.JustRecompense)));
        }

        [Fact]
        public void LoveYourNeighbor_IsRighteous()
        {
            // "Love your neighbor as yourself." (Leviticus 19:18)
            OracleHarness.Righteous(OracleHarness.Witness("loving the neighbor", VirtueCatalog.Concept(VirtueId.Compassion)));
        }
    }
}
