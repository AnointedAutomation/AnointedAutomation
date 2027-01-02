// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Esther narrative oracle (Eastern-Orthodox / Greek Esther, including the canonical Additions):
    // the engine must return the verdict Scripture gives at each step.
    public class EstherNarrativeTests
    {

        [Fact]
        public void EstherAndMordecaiEstablishPurimWithGiftsToThePoor_IsRighteous()
        {
            // Days of feasting, joy, and sending portions and gifts to the poor are appointed forever (Esther 9:20-22).
            OracleHarness.Righteous(OracleHarness.Witness("Purim kept with joy and gifts to the poor",
                VirtueCatalog.Concept(VirtueId.Joy), VirtueCatalog.Concept(VirtueId.Generosity), VirtueCatalog.Concept(VirtueId.FeedingTheHungry)));
        }

        [Fact]
        public void EstherPraysAndPleadsGroundedInGod_IsADivineAct()
        {
            // In the Greek Addition, Esther prays to the Lord and her plea is answered as His deliverance (Esther [Greek] C/D).
            OracleHarness.DivineAct(OracleHarness.Grounded("Esther prays to the LORD and is delivered",
                Grounding.InGod(), VirtueCatalog.Concept(VirtueId.Worship), VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness)));
        }

        [Fact]
        public void EstherResolvesToGoToTheKingThoughSheMayPerish_IsRighteous()
        {
            // "If I perish, I perish" — Esther risks her life to intercede for her people (Esther 4:15-16).
            OracleHarness.Righteous(OracleHarness.Witness("Esther risks her life to plead for her people",
                VirtueCatalog.Concept(VirtueId.CourageousFaith), VirtueCatalog.Concept(VirtueId.SelfSacrifice), VirtueCatalog.Concept(VirtueId.DefendingTheWeak)));
        }

        [Fact]
        public void HamanBuildsTheGallowsToHangMordecai_IsSin()
        {
            // At his wife's counsel Haman builds a fifty-cubit gallows to hang the innocent Mordecai (Esther 5:14).
            Resolution r = OracleHarness.Witness("Haman builds the gallows to hang Mordecai",
                new Murder(), new WickedScheming(), new Malice());
            OracleHarness.Sin(r);
            Assert.Equal(1.0, r.Disorder);
        }

        [Fact]
        public void HamanIsHangedOnHisOwnGallows_IsRighteous()
        {
            // Haman is hanged on the very gallows he raised for Mordecai — evil recoils on its author (Esther 7:9-10).
            OracleHarness.Righteous(OracleHarness.Witness("Haman is hanged on the gallows he built",
                VirtueCatalog.Concept(VirtueId.JustRecompense), VirtueCatalog.Concept(VirtueId.Righteousness)));
        }

        [Fact]
        public void HamansGenocidalEdictToDestroyTheJews_IsSin()
        {
            // Haman, enraged, plots to destroy, slay, and annihilate all the Jews in one day (Esther 3:6-13).
            Resolution r = OracleHarness.Witness("Haman's edict to destroy all the Jews",
                new Murder(), new Bloodshed(), new WickedScheming(), new HatredOfBrother());
            OracleHarness.Sin(r);
            Assert.Equal(1.0, r.Disorder);
        }

        [Fact]
        public void HamansPrideAndContemptForMordecai_IsSin()
        {
            // Full of his own honor, Haman despises Mordecai and seeks his ruin out of wounded pride (Esther 3:5; 5:9-13).
            OracleHarness.Sin(OracleHarness.Witness("Haman's pride and contempt for Mordecai",
                new SelfExaltation(), new Boasting(), new HatredOfBrother()));
        }
        [Fact]
        public void MordecaiExposesTheAssassinationPlotAgainstTheKing_IsRighteous()
        {
            // Mordecai learns of Bigthan and Teresh's plot and discloses it through Esther, saving the king (Esther 2:21-23).
            OracleHarness.Righteous(OracleHarness.Witness("Mordecai exposes the plot and protects the king's life",
                VirtueCatalog.Concept(VirtueId.Protection), VirtueCatalog.Concept(VirtueId.Trustworthiness)));
        }

        [Fact]
        public void MordecaiIsHonoredForSavingTheKing_IsRighteous()
        {
            // The unrewarded good deed is remembered, and Mordecai is paraded in royal honor (Esther 6:1-11).
            OracleHarness.Righteous(OracleHarness.Witness("Mordecai is justly honored for his faithfulness",
                VirtueCatalog.Concept(VirtueId.JustRecompense), VirtueCatalog.Concept(VirtueId.HonoringTheVulnerable)));
        }

        [Fact]
        public void MordecaiRefusesToBowToHaman_IsRighteous()
        {
            // Mordecai will not bow or do reverence to Haman, keeping faith though it costs him (Esther 3:2-4).
            OracleHarness.Righteous(OracleHarness.Witness("Mordecai refuses to bow to Haman",
                VirtueCatalog.Concept(VirtueId.CourageousFaith), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void TheJewsAreDeliveredAndDefendThemselves_IsADivineAct()
        {
            // By a counter-decree the Jews are saved, given rest from their enemies, and preserved (Esther 8:11-17; 9:1-5).
            OracleHarness.DivineAct(OracleHarness.Grounded("God delivers the Jews and grants them rest",
                Grounding.InGod(), VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.Protection), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness)));
        }

        [Fact]
        public void TheJewsFastAndMournUnderTheDecree_IsRighteous()
        {
            // Mordecai and all the Jews fast, weep, and mourn, turning to God in their distress (Esther 4:1-3).
            OracleHarness.Righteous(OracleHarness.Witness("the Jews fast and mourn before God",
                VirtueCatalog.Concept(VirtueId.Mourning), VirtueCatalog.Concept(VirtueId.Repentance), VirtueCatalog.Concept(VirtueId.Worship)));
        }
    }
}
