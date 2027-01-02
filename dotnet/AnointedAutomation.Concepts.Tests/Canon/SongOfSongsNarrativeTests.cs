// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Song of Songs narrative oracle: the engine must return the verdict Scripture gives at each step.
    // The Song celebrates covenant marital love between the bride (the Shulammite) and her beloved,
    // read by the Church as a figure of the love between Christ and His bride. Its delights are pure,
    // and its one warning is against rousing love out of its God-appointed order.
    public class SongOfSongsNarrativeTests
    {

        [Fact]
        public void ABridePerfectAndAGardenLockedFountainSealed_IsRighteous()
        {
            // "A garden locked is my sister, my bride, a spring locked, a fountain sealed." (Song 4:12)
            OracleHarness.Righteous(OracleHarness.Witness("the bride kept as a garden locked and a fountain sealed", VirtueCatalog.Concept(VirtueId.Purity), VirtueCatalog.Concept(VirtueId.SelfControl), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void BelovedDrawsHisBrideAndSheRejoices_IsRighteous()
        {
            // "Draw me after you; let us run... we will exult and rejoice in you." (Song 1:4)
            OracleHarness.Righteous(OracleHarness.Witness("the beloved draws his bride and they rejoice together", VirtueCatalog.Concept(VirtueId.Joy), VirtueCatalog.Concept(VirtueId.Kindness), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness)));
        }
        [Fact]
        public void BrideLongingForTheKissesOfHerBeloved_IsRighteous()
        {
            // "Let him kiss me with the kisses of his mouth! For your love is better than wine." (Song 1:2)
            OracleHarness.Righteous(OracleHarness.Witness("the bride yearns purely for her beloved's love", VirtueCatalog.Concept(VirtueId.Purity), VirtueCatalog.Concept(VirtueId.Joy), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness)));
        }

        [Fact]
        public void HisBannerOverHerWasLove_IsRighteous()
        {
            // "He brought me to the banqueting house, and his banner over me was love." (Song 2:4)
            OracleHarness.Righteous(OracleHarness.Witness("the beloved shelters his bride under the banner of love", VirtueCatalog.Concept(VirtueId.Protection), VirtueCatalog.Concept(VirtueId.Kindness), VirtueCatalog.Concept(VirtueId.Gentleness)));
        }

        [Fact]
        public void LoveIsStrongAsDeathAndManyWatersCannotQuenchIt_IsRighteous()
        {
            // "Set me as a seal upon your heart... for love is strong as death... Many waters cannot quench love." (Song 8:6-7)
            OracleHarness.Righteous(OracleHarness.Witness("covenant love proves strong as death and unquenchable", VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.Endurance), VirtueCatalog.Concept(VirtueId.SelfSacrifice)));
        }

        [Fact]
        public void MyBelovedIsMineAndIAmHis_IsRighteous()
        {
            // "My beloved is mine, and I am his; he grazes among the lilies." (Song 2:16; 6:3)
            OracleHarness.Righteous(OracleHarness.Witness("the bride and beloved belong wholly to one another", VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.Fidelity), VirtueCatalog.Concept(VirtueId.Joy)));
        }

        [Fact]
        public void TheBelovedPraisesHisBrideAsAltogetherFair_IsRighteous()
        {
            // "Behold, you are beautiful, my love... there is no flaw in you." (Song 1:15; 4:7)
            OracleHarness.Righteous(OracleHarness.Witness("the beloved honors his bride as wholly fair and flawless", VirtueCatalog.Concept(VirtueId.Kindness), VirtueCatalog.Concept(VirtueId.HonoringTheVulnerable), VirtueCatalog.Concept(VirtueId.RejoicingInTruth)));
        }

        [Fact]
        public void TheBrideSeeksHerBelovedThroughTheCityUntilSheFindsHim_IsRighteous()
        {
            // "I will seek him whom my soul loves... I found him whom my soul loves." (Song 3:1-4)
            OracleHarness.Righteous(OracleHarness.Witness("the bride seeks her beloved through the night until she finds him", VirtueCatalog.Concept(VirtueId.Endurance), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.Patience)));
        }

        [Fact]
        public void TheCatchingOfTheLittleFoxesThatSpoilTheVineyard_IsRighteous()
        {
            // "Catch the foxes for us, the little foxes that spoil the vineyards." (Song 2:15)
            OracleHarness.Righteous(OracleHarness.Witness("guarding the vineyard of love from the little foxes that would spoil it", VirtueCatalog.Concept(VirtueId.Protection), VirtueCatalog.Concept(VirtueId.SelfControl), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void TheChargeNotToStirUpLoveUntilItPleases_IsRighteous()
        {
            // "I adjure you... that you not stir up or awaken love until it pleases." (Song 2:7; 3:5; 8:4)
            OracleHarness.Righteous(OracleHarness.Witness("the daughters of Jerusalem are charged to keep love in its appointed order", VirtueCatalog.Concept(VirtueId.SelfControl), VirtueCatalog.Concept(VirtueId.Purity), VirtueCatalog.Concept(VirtueId.CreationOrder)));
        }

        [Fact]
        public void TheManWhoWouldBuyLoveWithAllHisWealthIsUtterlyScorned_IsSin()
        {
            // "If a man offered for love all the wealth of his house, he would be utterly despised." (Song 8:7)
            OracleHarness.Sin(OracleHarness.Witness("a man tries to purchase covenant love with the wealth of his house", new LoveOfMoney(), new Covetousness()));
        }

        [Fact]
        public void TheWatchmenBeatAndWoundTheSeekingBride_IsSin()
        {
            // "The watchmen found me... they beat me, they bruised me, they took away my veil." (Song 5:7)
            OracleHarness.Sin(OracleHarness.Witness("the city watchmen strike and wound the bride who seeks her beloved", new Oppression(), new Wrongdoing(), new Rudeness()));
        }
    }
}
