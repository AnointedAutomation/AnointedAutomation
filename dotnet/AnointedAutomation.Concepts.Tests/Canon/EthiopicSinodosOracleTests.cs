// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Oracle 74-81: the Ethiopic broader New Testament (Sinodos and related): Sirate Tsion, Tizaz,
    // Gitsew, Abtilis, the two Books of the Covenant (Dominos), Clement, and Didascalia. These are
    // books of church order and apostolic teaching; their calling is holiness, love, justice, and
    // mercy to the penitent.
    [Trait("Canon", "EthiopicNonLoadBearing")]
    public class EthiopicSinodosOracleTests
    {
        [Fact]
        public void SirateTsion_RightOrderAndHolyWorship_IsRighteous()
        {
            OracleHarness.Righteous(OracleHarness.Witness("the order of Zion", VirtueCatalog.Concept(VirtueId.Worship), VirtueCatalog.Concept(VirtueId.ObedienceToGod)));
        }

        [Fact]
        public void Tizaz_TheCommandToLoveGodAndNeighbor_IsRighteous()
        {
            OracleHarness.Righteous(OracleHarness.Witness("love God and neighbor", VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.ObedienceToGod)));
        }

        [Fact]
        public void Gitsew_RestoringTheErringInMercy_IsRighteous()
        {
            OracleHarness.Righteous(OracleHarness.Witness("restoring the erring", VirtueCatalog.Concept(VirtueId.Forgiveness), VirtueCatalog.Concept(VirtueId.Repentance)));
        }

        [Fact]
        public void Abtilis_CharityToTheNeedy_IsRighteous()
        {
            OracleHarness.Righteous(OracleHarness.Witness("charity to the needy", VirtueCatalog.Concept(VirtueId.Generosity), VirtueCatalog.Concept(VirtueId.Compassion)));
        }

        [Fact]
        public void FirstDominos_TheLordsTeachingAndMercy_IsRighteous()
        {
            OracleHarness.Righteous(OracleHarness.Witness("the Book of the Covenant", VirtueCatalog.Concept(VirtueId.Worship), VirtueCatalog.Concept(VirtueId.Compassion)));
        }

        [Fact]
        public void SecondDominos_FaithfulnessAndHopeOfHisComing_IsRighteous()
        {
            OracleHarness.Righteous(OracleHarness.Witness("faithfulness and hope", VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.Trust)));
        }

        [Fact]
        public void Clement_OrderRepentanceAndCharity_IsRighteous()
        {
            OracleHarness.Righteous(OracleHarness.Witness("apostolic order via Clement", VirtueCatalog.Concept(VirtueId.Repentance), VirtueCatalog.Concept(VirtueId.Generosity)));
        }

        [Fact]
        public void Didascalia_MercyToThePenitentAndCareForOrphans_IsRighteous()
        {
            // The Didascalia urges receiving the penitent with mercy and caring for the orphan.
            OracleHarness.Righteous(OracleHarness.Witness("mercy to the penitent, care for orphans",
                VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.HonoringTheVulnerable)));
        }

        [Fact]
        public void Didascalia_RefusingMercyToThePenitent_IsSin()
        {
            // To crush the contrite rather than restore them offends the mercy of God.
            OracleHarness.Sin(OracleHarness.Witness("refusing mercy to the penitent", new Condemnation()));
        }
    }
}
