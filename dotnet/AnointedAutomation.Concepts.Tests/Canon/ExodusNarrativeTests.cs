// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Exodus narrative oracle: the engine must return the verdict Scripture gives at each step.
    public class ExodusNarrativeTests
    {

        [Fact]
        public void GodCallsMosesFromTheBurningBush_IsDivineAct()
        {
            // "I have surely seen the affliction of my people... and am come down to deliver them." (Exodus 3:7-8)
            OracleHarness.DivineAct(OracleHarness.Witness("God calls Moses to deliver Israel", VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.PromiseFulfilled)));
        }

        [Fact]
        public void GodFeedsIsraelWithMannaInTheWilderness_IsDivineAct()
        {
            // "Behold, I will rain bread from heaven for you." (Exodus 16:4)
            OracleHarness.DivineAct(OracleHarness.Witness("God feeds Israel with manna", VirtueCatalog.Concept(VirtueId.FeedingTheHungry), VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void GodGivesTheLawAtSinai_IsDivineAct()
        {
            // God speaks the Ten Commandments and establishes his covenant (Exodus 20:1-17; 24:7-8).
            OracleHarness.DivineAct(OracleHarness.Witness("God gives the Law and covenant at Sinai", VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.TeachingTruth), VirtueCatalog.Concept(VirtueId.Righteousness)));
        }

        [Fact]
        public void GodHearsAndRemembersHisCovenant_IsDivineAct()
        {
            // "God remembered his covenant with Abraham, with Isaac, and with Jacob." (Exodus 2:24)
            OracleHarness.DivineAct(OracleHarness.Witness("God remembers his covenant with the patriarchs", VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.Compassion)));
        }

        [Fact]
        public void GodPartsTheRedSeaAndSavesIsrael_IsDivineAct()
        {
            // "The LORD saved Israel that day out of the hand of the Egyptians." (Exodus 14:21-30)
            OracleHarness.DivineAct(OracleHarness.Witness("God divides the Red Sea and saves Israel", VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.Protection), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void GodPassesOverAndDeliversIsraelFromEgypt_IsDivineAct()
        {
            // The LORD brings Israel out of Egypt by the blood of the lamb (Exodus 12:13, 51).
            OracleHarness.DivineAct(OracleHarness.Witness("God delivers Israel out of Egypt", VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.Protection), VirtueCatalog.Concept(VirtueId.PromiseFulfilled)));
        }

        [Fact]
        public void GodSendsThePlaguesAsJustJudgment_IsDivineAct()
        {
            // "Against all the gods of Egypt I will execute judgment." (Exodus 12:12)
            OracleHarness.DivineAct(OracleHarness.Witness("God judges Egypt through the plagues", VirtueCatalog.Concept(VirtueId.JustRecompense), VirtueCatalog.Concept(VirtueId.DefendingTheWeak)));
        }

        [Fact]
        public void IsraelKeepsThePassoverInObedience_IsRighteous()
        {
            // Israel keeps the Passover as the LORD commanded (Exodus 12:28).
            OracleHarness.Righteous(OracleHarness.Witness("Israel keeps the first Passover", VirtueCatalog.Concept(VirtueId.ObedienceToGod), VirtueCatalog.Concept(VirtueId.Fidelity), VirtueCatalog.Concept(VirtueId.Trust)));
        }

        [Fact]
        public void IsraelWorshipsTheGoldenCalf_IsSinGroundedInAnIdol()
        {
            // "These be thy gods, O Israel, which brought thee up out of the land of Egypt." (Exodus 32:4-8)
            OracleHarness.Sin(OracleHarness.Grounded("Israel worships the golden calf", Grounding.InIdol("the golden calf"), new FalseWorship(), new GravenImage(), new Defiance()));
        }

        [Fact]
        public void PharaohCommandsHebrewSonsDrowned_IsSin()
        {
            // "Every son that is born ye shall cast into the river." (Exodus 1:22)
            Resolution r = OracleHarness.Witness("Pharaoh orders the Hebrew infants killed", new Murder(), new Bloodshed());
            OracleHarness.Sin(r);
            Assert.Equal(1.0, r.Disorder);
        }
        [Fact]
        public void PharaohEnslavesIsrael_IsSin()
        {
            // Pharaoh oppresses Israel with hard bondage (Exodus 1:11-14).
            OracleHarness.Sin(OracleHarness.Witness("Pharaoh enslaves Israel", new Oppression(), new Wrongdoing()));
        }

        [Fact]
        public void PharaohHardensHisHeartAndRefusesToReleaseIsrael_IsSin()
        {
            // Pharaoh will not let the people go and increases their burdens (Exodus 5:2-9).
            OracleHarness.Sin(OracleHarness.Witness("Pharaoh refuses to free Israel and oppresses harder", new Defiance(), new Oppression(), new SelfExaltation()));
        }

        [Fact]
        public void TheGloryOfTheLordFillsTheTabernacle_IsDivineAct()
        {
            // "The glory of the LORD filled the tabernacle." (Exodus 40:34-38)
            OracleHarness.DivineAct(OracleHarness.Witness("God's glory fills the finished tabernacle", VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.PromiseFulfilled), VirtueCatalog.Concept(VirtueId.Worship)));
        }

        [Fact]
        public void TheMidwivesFearGodAndSpareTheChildren_IsRighteous()
        {
            // The midwives feared God and saved the male children alive (Exodus 1:17-21).
            OracleHarness.Righteous(OracleHarness.Witness("the midwives spare the Hebrew sons", VirtueCatalog.Concept(VirtueId.ObedienceToGod), VirtueCatalog.Concept(VirtueId.Protection), VirtueCatalog.Concept(VirtueId.CourageousFaith)));
        }
    }
}
