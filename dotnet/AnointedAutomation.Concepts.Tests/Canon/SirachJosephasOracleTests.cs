// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Oracle 45 & 46: Sirach (Joshua son of Sirach) and Josephas son of Bengorion (Ethiopic Yosippon).
    public class SirachJosephasOracleTests
    {

        [Fact]
        public void Josephas_ApostasyBringsRuin_IsSin()
        {
            // And ruined when they turned to idols and treachery.
            OracleHarness.Sin(OracleHarness.Witness("apostasy brings ruin", new FalseWorship(), new Defiance()));
        }

        [Fact]
        public void Josephas_FaithfulnessAcrossHistory_IsRighteous()
        {
            // The Ethiopic history recounts the people kept by God when they were faithful.
            OracleHarness.Righteous(OracleHarness.Witness("faithfulness across history",
                VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.ObedienceToGod)));
        }
        [Fact]
        public void Sirach_MercyAndAlmsgiving_IsRighteous()
        {
            // "Water extinguishes a blazing fire: so almsgiving atones for sin." (Sirach 3:30; 4:1-10)
            OracleHarness.Righteous(OracleHarness.Witness("almsgiving and mercy", VirtueCatalog.Concept(VirtueId.Generosity), VirtueCatalog.Concept(VirtueId.Compassion)));
        }

        [Fact]
        public void Sirach_TheFearOfTheLord_IsRighteous()
        {
            // "The fear of the Lord is the beginning of wisdom." (Sirach 1:14)
            OracleHarness.Righteous(OracleHarness.Witness("the fear of the Lord", VirtueCatalog.Concept(VirtueId.Humility), VirtueCatalog.Concept(VirtueId.ObedienceToGod)));
        }
    }
}
