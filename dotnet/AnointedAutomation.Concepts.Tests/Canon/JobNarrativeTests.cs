// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Job narrative oracle: the engine must return the verdict Scripture gives at each step.
    public class JobNarrativeTests
    {
        [Fact]
        public void JobIsBlamelessAndUpright_IsRighteous()
        {
            // "That man was blameless and upright, one who feared God and turned away from evil." (Job 1:1)
            OracleHarness.Righteous(OracleHarness.Witness(
                "Job lives blameless, upright, fearing God",
                VirtueCatalog.Concept(VirtueId.Righteousness), VirtueCatalog.Concept(VirtueId.ObedienceToGod), VirtueCatalog.Concept(VirtueId.Purity)));
        }

        [Fact]
        public void JobSanctifiesAndOffersBurntOfferingsForHisChildren_IsRighteous()
        {
            // "Job ... offered burnt offerings according to the number of them all ... Thus Job did continually." (Job 1:5)
            OracleHarness.Righteous(OracleHarness.Witness(
                "Job rises early to sacrifice and intercede for his children",
                VirtueCatalog.Concept(VirtueId.Worship), VirtueCatalog.Concept(VirtueId.Atonement)));
        }

        [Fact]
        public void TheAdversaryAccusesAndSchemesAgainstJob_IsSin()
        {
            // "Does Job fear God for nothing? ... stretch out your hand and touch all that he has." (Job 1:9-11)
            OracleHarness.Sin(OracleHarness.Witness(
                "the accuser schemes to ruin the righteous Job",
                new WickedScheming(), new Slander(), new Malice()));
        }

        [Fact]
        public void JobWorshipsAfterLosingEverything_IsRighteous()
        {
            // "The Lord gave, and the Lord has taken away; blessed be the name of the Lord." (Job 1:20-21)
            OracleHarness.Righteous(OracleHarness.Witness(
                "stripped of all, Job falls down and worships and trusts God",
                VirtueCatalog.Concept(VirtueId.Worship), VirtueCatalog.Concept(VirtueId.Trust), VirtueCatalog.Concept(VirtueId.Endurance)));
        }

        [Fact]
        public void JobDoesNotChargeGodWithWrong_IsRighteous()
        {
            // "In all this Job did not sin or charge God with wrong." (Job 1:22; 2:10)
            OracleHarness.Righteous(OracleHarness.Witness(
                "Job receives evil from God's hand without sinning",
                VirtueCatalog.Concept(VirtueId.Patience), VirtueCatalog.Concept(VirtueId.Fidelity), VirtueCatalog.Concept(VirtueId.SelfControl)));
        }

        [Fact]
        public void JobsWifeCounselsHimToCurseGod_IsSin()
        {
            // "Do you still hold fast your integrity? Curse God and die." (Job 2:9)
            OracleHarness.Sin(OracleHarness.Witness(
                "Job's wife urges him to curse God and die",
                new Blasphemy(), new Rebellion()));
        }

        [Fact]
        public void JobsFriendsCondemnTheInnocentSufferer_IsSin()
        {
            // The friends accuse the blameless man of hidden guilt with false witness. (Job 8:6; 22:5-9)
            OracleHarness.Sin(OracleHarness.Witness(
                "the friends condemn the innocent and bear false witness against Job",
                new Condemnation(), new FalseWitness(), new Slander()));
        }

        [Fact]
        public void JobRecountsHisCareForThePoorAndVulnerable_IsRighteous()
        {
            // "I delivered the poor ... the blind ... the lame ... I was a father to the needy." (Job 29:12-16)
            OracleHarness.Righteous(OracleHarness.Witness(
                "Job recalls delivering the poor, the orphan, the blind, and the needy",
                VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.DefendingTheWeak), VirtueCatalog.Concept(VirtueId.HonoringTheVulnerable), VirtueCatalog.Concept(VirtueId.Compassion)));
        }

        [Fact]
        public void JobOathOfFeedingTheHungryAndClothingTheNaked_IsRighteous()
        {
            // "I have not eaten my morsel alone ... if I have seen anyone perish for lack of clothing." (Job 31:16-20)
            OracleHarness.Righteous(OracleHarness.Witness(
                "Job swears he fed the hungry and clothed the naked",
                VirtueCatalog.Concept(VirtueId.FeedingTheHungry), VirtueCatalog.Concept(VirtueId.ClothingTheNaked), VirtueCatalog.Concept(VirtueId.Generosity)));
        }

        [Fact]
        public void GodAnswersJobOutOfTheWhirlwind_IsADivineAct()
        {
            // "Where were you when I laid the foundation of the earth?" (Job 38:4)
            OracleHarness.DivineAct(OracleHarness.Witness(
                "God answers from the whirlwind, declaring the order of creation",
                VirtueCatalog.Concept(VirtueId.CreationOrder), VirtueCatalog.Concept(VirtueId.TeachingTruth), VirtueCatalog.Concept(VirtueId.Goodness)));
        }

        [Fact]
        public void JobRepentsInDustAndAshes_IsRighteous()
        {
            // "I despise myself, and repent in dust and ashes." (Job 42:6)
            OracleHarness.Righteous(OracleHarness.Witness(
                "Job repents before God in dust and ashes",
                VirtueCatalog.Concept(VirtueId.Repentance), VirtueCatalog.Concept(VirtueId.Humility), VirtueCatalog.Concept(VirtueId.PovertyOfSpirit)));
        }

        [Fact]
        public void JobIntercedesForHisFriends_IsRighteous()
        {
            // "My servant Job shall pray for you ... and the Lord accepted Job's prayer." (Job 42:8-9)
            OracleHarness.Righteous(OracleHarness.Witness(
                "Job prays for the friends who wronged him",
                VirtueCatalog.Concept(VirtueId.Forgiveness), VirtueCatalog.Concept(VirtueId.Atonement), VirtueCatalog.Concept(VirtueId.Peacemaking)));
        }

        [Fact]
        public void GodRestoresJobsFortunesTwofold_IsADivineAct()
        {
            // "And the Lord restored the fortunes of Job ... gave Job twice as much as he had before." (Job 42:10)
            OracleHarness.DivineAct(OracleHarness.Witness(
                "God restores Job and gives him double for his trouble",
                VirtueCatalog.Concept(VirtueId.RestoringLife), VirtueCatalog.Concept(VirtueId.JustRecompense), VirtueCatalog.Concept(VirtueId.Goodness)));
        }
    }
}
