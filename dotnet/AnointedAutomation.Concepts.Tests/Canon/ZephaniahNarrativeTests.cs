// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Zephaniah narrative oracle: the engine must return the verdict Scripture gives at each step.
    public class ZephaniahNarrativeTests
    {
        [Fact]
        public void GodDeclaresTheGreatDayOfJudgmentOverTheWholeEarth_IsADivineAct()
        {
            // I will utterly sweep away everything from the face of the earth, declares the LORD (Zephaniah 1:2-3).
            OracleHarness.DivineAct(OracleHarness.Witness("the LORD announces His just judgment to sweep away the corruption of the whole land",
                VirtueCatalog.Concept(VirtueId.JustRecompense), VirtueCatalog.Concept(VirtueId.Righteousness)));
        }

        [Fact]
        public void GodGathersTheOutcastAndRestoresTheFortunesOfHisPeople_IsADivineAct()
        {
            // I will save the lame and gather the outcast; I will restore your fortunes before your eyes, says the LORD (Zephaniah 3:19-20).
            OracleHarness.DivineAct(OracleHarness.Witness("the LORD saves the lame, gathers the outcast, and restores the fortunes of His people, gathering them home",
                VirtueCatalog.Concept(VirtueId.HonoringTheVulnerable), VirtueCatalog.Concept(VirtueId.RestoringLife), VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.PromiseFulfilled)));
        }

        [Fact]
        public void GodJudgesPhilistiaMoabAndAmmonForTheirTaunts_IsADivineAct()
        {
            // I have heard the taunts of Moab and the revilings of the Ammonites, how they have taunted My people (Zephaniah 2:4-11).
            OracleHarness.DivineAct(OracleHarness.Witness("the LORD justly judges Philistia, Moab, and Ammon and defends the remnant of His people whom they reviled",
                VirtueCatalog.Concept(VirtueId.JustRecompense), VirtueCatalog.Concept(VirtueId.DefendingTheWeak), VirtueCatalog.Concept(VirtueId.Righteousness)));
        }

        [Fact]
        public void GodLeavesAHumbleAndLowlyRemnantWhoTrustInHisName_IsADivineAct()
        {
            // I will leave in your midst a people humble and lowly; they shall seek refuge in the name of the LORD (Zephaniah 3:12-13).
            OracleHarness.DivineAct(OracleHarness.Witness("the LORD leaves a humble and lowly remnant who take refuge in His name and speak no lies",
                VirtueCatalog.Concept(VirtueId.Protection), VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.Humility)));
        }

        [Fact]
        public void GodPromisesToPurifyThePeoplesSpeechToCallOnHisName_IsADivineAct()
        {
            // For at that time I will change the speech of the peoples to a pure speech, that all of them may call upon the LORD (Zephaniah 3:9).
            OracleHarness.DivineAct(OracleHarness.Witness("the LORD purifies the lips of the peoples that all may call upon His name and serve Him with one accord",
                VirtueCatalog.Concept(VirtueId.Purity), VirtueCatalog.Concept(VirtueId.RestoringLife), VirtueCatalog.Concept(VirtueId.PromiseFulfilled)));
        }

        [Fact]
        public void GodRejoicesOverHisPeopleWithGladnessAndQuietsThemWithLove_IsADivineAct()
        {
            // The LORD your God is in your midst, a mighty one who will save; He will rejoice over you with gladness and quiet you by His love (Zephaniah 3:17).
            OracleHarness.DivineAct(OracleHarness.Witness("the LORD rejoices over His people with gladness, quiets them by His love, and exults over them with loud singing",
                VirtueCatalog.Concept(VirtueId.Joy), VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness)));
        }

        [Fact]
        public void HerProphetsAreTreacherousAndPriestsProfaneWhatIsHoly_IsSin()
        {
            // Her prophets are fickle, treacherous men; her priests profane what is holy and do violence to the law (Zephaniah 3:4).
            OracleHarness.Sin(OracleHarness.Witness("the prophets of Jerusalem are treacherous and her priests profane the sanctuary and do violence to the law",
                new Treachery(), new Defilement(), new Lawlessness()));
        }

        [Fact]
        public void JerusalemsOfficialsAreRoaringLionsAndJudgesAreEveningWolves_IsSin()
        {
            // Her officials within her are roaring lions; her judges are evening wolves that leave nothing till the morning (Zephaniah 3:1-3).
            Resolution r = OracleHarness.Witness("the officials of Jerusalem are roaring lions and her judges are evening wolves who devour the people",
                new Oppression(), new Bloodshed(), new LoveOfMoney(), new Lawlessness());
            OracleHarness.Sin(r);
            Assert.Equal(1.0, r.Disorder);
        }

        [Fact]
        public void JudahWorshipsBaalAndBowsToTheHostOfHeaven_IsSin()
        {
            // I will cut off the remnant of Baal, and those who bow down on the roofs to the host of the heavens (Zephaniah 1:4-5).
            OracleHarness.Sin(OracleHarness.Grounded("Judah burns incense to Baal and bows to the starry host upon their rooftops",
                Grounding.InIdol("Baal"), new FalseWorship(), VirtueCatalog.Concept(VirtueId.Worship)));
        }

        [Fact]
        public void NinevehBoastsThatThereIsNoneBesidesHer_IsSin()
        {
            // This is the exultant city that said in her heart, I am, and there is no one else (Zephaniah 2:15).
            OracleHarness.Sin(OracleHarness.Witness("Nineveh, the exultant city, boasts in her heart that there is none besides her",
                new SelfExaltation(), new Boasting(), new SelfSeeking()));
        }

        [Fact]
        public void TheComplacentSayTheLordWillDoNothing_IsSin()
        {
            // I will punish the men who are complacent, who say in their hearts, the LORD will not do good, nor will He do ill (Zephaniah 1:12).
            OracleHarness.Sin(OracleHarness.Witness("the complacent men say in their hearts that the LORD will do neither good nor ill",
                new Laziness(), new SelfExaltation(), new Disobedience()));
        }

        [Fact]
        public void TheDayOfTheLordIsAtHandAsWrathAndDistress_IsADivineAct()
        {
            // The great day of the LORD is near; a day of wrath, a day of distress and anguish (Zephaniah 1:14-18).
            OracleHarness.DivineAct(OracleHarness.Witness("the LORD brings near the great Day of the LORD, a day of wrath and just reckoning against sin",
                VirtueCatalog.Concept(VirtueId.JustRecompense), VirtueCatalog.Concept(VirtueId.Righteousness)));
        }

        [Fact]
        public void TheLordWithinHerIsRighteousAndDoesNoInjustice_IsADivineAct()
        {
            // The LORD within her is righteous; He does no injustice; every morning He shows forth His justice (Zephaniah 3:5).
            OracleHarness.DivineAct(OracleHarness.Witness("the LORD in the midst of the city is righteous and does no injustice, bringing His justice to light every morning",
                VirtueCatalog.Concept(VirtueId.Righteousness), VirtueCatalog.Concept(VirtueId.JustRecompense), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void TheOfficialsClotheThemselvesInForeignAttireAndPlunder_IsSin()
        {
            // I will punish the officials and the king's sons and all who fill their master's house with violence and fraud (Zephaniah 1:8-9).
            Resolution r = OracleHarness.Witness("the officials and the king's sons fill their master's house with violence and fraud",
                new Bloodshed(), new Oppression(), new Lying(), new Theft());
            OracleHarness.Sin(r);
            Assert.Equal(1.0, r.Disorder);
        }

        [Fact]
        public void ThePeopleSwearByMilcomAndTurnBackFromTheLord_IsSin()
        {
            // Those who bow down and swear to the LORD and yet swear by Milcom, who have turned back from following the LORD (Zephaniah 1:5-6).
            OracleHarness.Sin(OracleHarness.Grounded("the people swear by Milcom and turn back from following the LORD",
                Grounding.InIdol("Milcom"), new FalseWorship(), new Treachery(), new CovenantBreaking()));
        }

        [Fact]
        public void ZephaniahCallsTheNationToSeekTheLordInHumility_IsRighteous()
        {
            // Seek the LORD, all you humble of the land; seek righteousness, seek humility (Zephaniah 2:1-3).
            OracleHarness.Righteous(OracleHarness.Witness("Zephaniah calls the humble of the land to gather, seek the LORD, and pursue righteousness and humility",
                VirtueCatalog.Concept(VirtueId.Repentance), VirtueCatalog.Concept(VirtueId.Humility), VirtueCatalog.Concept(VirtueId.Righteousness), VirtueCatalog.Concept(VirtueId.Worship)));
        }
    }
}
