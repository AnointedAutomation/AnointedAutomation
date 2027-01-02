// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Ecclesiastes narrative oracle: the engine must return the verdict Scripture gives at each step.
    // Qoheleth (the Preacher) weighs life "under the sun" and lands on the fear of God as the whole of man.
    public class EcclesiastesNarrativeTests
    {

        [Fact]
        public void DrawingNearToListenInTheHouseOfGod_IsRighteous()
        {
            // "Guard your steps when you go to the house of God... let your words be few, for God is in heaven." (Ecclesiastes 5:1-2)
            OracleHarness.Righteous(OracleHarness.Witness("guarding one's steps and words before God", VirtueCatalog.Concept(VirtueId.Worship), VirtueCatalog.Concept(VirtueId.Humility)));
        }

        [Fact]
        public void GodBringingEveryDeedIntoJudgment_IsADivineAct()
        {
            // "God will bring every deed into judgment, with every secret thing, whether good or evil." (Ecclesiastes 12:14)
            OracleHarness.DivineAct(OracleHarness.Witness("God brings every deed and secret into judgment", VirtueCatalog.Concept(VirtueId.JustRecompense), VirtueCatalog.Concept(VirtueId.Righteousness)));
        }
        [Fact]
        public void GodMadeEverythingBeautifulInItsTime_IsADivineAct()
        {
            // "He has made everything beautiful in its time... a time for every matter under heaven." (Ecclesiastes 3:1-11)
            OracleHarness.DivineAct(OracleHarness.Witness("God appoints a season for everything", VirtueCatalog.Concept(VirtueId.CreationOrder), VirtueCatalog.Concept(VirtueId.Goodness)));
        }

        [Fact]
        public void GodSettingEternityInTheHumanHeart_IsADivineAct()
        {
            // "He has put eternity into man's heart." (Ecclesiastes 3:11)
            OracleHarness.DivineAct(OracleHarness.Witness("God places eternity in the heart", VirtueCatalog.Concept(VirtueId.CreationOrder), VirtueCatalog.Concept(VirtueId.Goodness)));
        }

        [Fact]
        public void QohelethChasingPleasureAndPossessionsAsHisPortion_IsSin()
        {
            // "I made great works... whatever my eyes desired I did not keep from them... all was vanity and a striving after wind." (Ecclesiastes 2:1-11)
            OracleHarness.Sin(OracleHarness.Witness("the Preacher heaps up pleasure, houses, and treasure for himself", new SelfSeeking(), new LoveOfMoney(), new Overindulgence()));
        }

        [Fact]
        public void ReceivingFoodToilAndJoyAsTheGiftOfGod_IsRighteous()
        {
            // "Behold, what I have seen to be good and fitting is to eat and drink and find enjoyment in his toil... this is the gift of God." (Ecclesiastes 5:18-19)
            OracleHarness.Righteous(OracleHarness.Witness("eating, drinking, and rejoicing in one's toil as God's gift", VirtueCatalog.Concept(VirtueId.Joy), VirtueCatalog.Concept(VirtueId.Goodness), VirtueCatalog.Concept(VirtueId.Trust)));
        }

        [Fact]
        public void RememberingYourCreatorInTheDaysOfYouth_IsRighteous()
        {
            // "Remember also your Creator in the days of your youth." (Ecclesiastes 12:1)
            OracleHarness.Righteous(OracleHarness.Witness("remembering the Creator in youth", VirtueCatalog.Concept(VirtueId.Worship), VirtueCatalog.Concept(VirtueId.ObedienceToGod)));
        }

        [Fact]
        public void TheFoolGivenToFollyAndCarousing_IsSin()
        {
            // "The heart of fools is in the house of mirth... laughter of the fools." (Ecclesiastes 7:4-6)
            OracleHarness.Sin(OracleHarness.Witness("the fool feasting in mindless mirth", new Carousing(), new Laziness()));
        }

        [Fact]
        public void TheLoverOfMoneyNeverSatisfied_IsSin()
        {
            // "He who loves money will not be satisfied with money." (Ecclesiastes 5:10)
            OracleHarness.Sin(OracleHarness.Witness("the insatiable love of money and wealth", new LoveOfMoney(), new Covetousness()));
        }

        [Fact]
        public void TheOppressionsDoneUnderTheSun_AreSin()
        {
            // "I saw all the oppressions that are done under the sun... and they had no comforter." (Ecclesiastes 4:1)
            OracleHarness.Sin(OracleHarness.Witness("the tears of the oppressed who have no comforter", new Oppression(), new Heartlessness()));
        }

        [Fact]
        public void TheWholeDutyOfManToFearGodAndKeepHisCommandments_IsRighteous()
        {
            // "Fear God and keep his commandments, for this is the whole duty of man." (Ecclesiastes 12:13)
            OracleHarness.Righteous(OracleHarness.Witness("fear God and keep his commandments", VirtueCatalog.Concept(VirtueId.ObedienceToGod), VirtueCatalog.Concept(VirtueId.Humility), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void TwoAreBetterThanOneBearingOneAnotherUp_IsRighteous()
        {
            // "Two are better than one... if they fall, one will lift up his fellow." (Ecclesiastes 4:9-12)
            OracleHarness.Righteous(OracleHarness.Witness("companions lift up the one who falls", VirtueCatalog.Concept(VirtueId.Kindness), VirtueCatalog.Concept(VirtueId.Protection)));
        }
    }
}
