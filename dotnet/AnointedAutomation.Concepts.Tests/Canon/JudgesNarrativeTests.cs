// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Judges narrative oracle: the engine must return the verdict Scripture gives at each step.
    public class JudgesNarrativeTests
    {

        [Fact]
        public void AbimelechMurdersHisSeventyBrothers_IsSin()
        {
            // "He murdered his seventy brothers... on one stone." (Judges 9:5)
            Resolution r = OracleHarness.Witness("Abimelech murders his seventy brothers on one stone to seize power", new Murder(), new Bloodshed(), new SelfishAmbition(), new Treachery());
            OracleHarness.Sin(r);
            Assert.Equal(1.0, r.Disorder);
        }

        [Fact]
        public void DeborahAndBarakSingPraiseToTheLordForVictory_IsRighteous()
        {
            // "On that day Deborah and Barak son of Abinoam sang this song: 'When the princes... willingly offer themselves, praise the LORD!'" (Judges 5:1-3)
            OracleHarness.Righteous(OracleHarness.Witness("Deborah and Barak sing praise to the LORD for the victory He gave", VirtueCatalog.Concept(VirtueId.Worship), VirtueCatalog.Concept(VirtueId.Joy), VirtueCatalog.Concept(VirtueId.RejoicingInTruth)));
        }

        [Fact]
        public void DeborahJudgesIsraelAndSummonsBarakAtGodsWord_IsRighteous()
        {
            // "Deborah... was leading Israel at that time... 'The LORD, the God of Israel, commands you.'" (Judges 4:4-7)
            OracleHarness.Righteous(OracleHarness.Witness("Deborah judges Israel and delivers God's word to Barak to muster the deliverance", VirtueCatalog.Concept(VirtueId.TeachingTruth), VirtueCatalog.Concept(VirtueId.CourageousFaith), VirtueCatalog.Concept(VirtueId.ObedienceToGod), VirtueCatalog.Concept(VirtueId.Righteousness)));
        }

        [Fact]
        public void EveryoneDidWhatWasRightInHisOwnEyes_IsSin()
        {
            // "In those days Israel had no king; everyone did as they saw fit." (Judges 21:25)
            OracleHarness.Sin(OracleHarness.Witness("with no king in Israel, everyone does what is right in his own eyes", new Lawlessness(), new Chaos(), new Defiance()));
        }

        [Fact]
        public void GideonMakesAnEphodThatBecomesASnare_IsSin()
        {
            // "All Israel prostituted themselves by worshiping it there, and it became a snare to Gideon and his family." (Judges 8:27)
            OracleHarness.Sin(OracleHarness.Grounded("Gideon makes a golden ephod that Israel worships, ensnaring his house", Grounding.InIdol("Ephod"), new FalseWorship(), new GravenImage()));
        }

        [Fact]
        public void GideonTearsDownTheAltarOfBaal_IsRighteous()
        {
            // "Tear down your father's altar to Baal and cut down the Asherah pole beside it." (Judges 6:25-27)
            OracleHarness.Righteous(OracleHarness.Witness("Gideon tears down his father's altar to Baal and the Asherah pole in obedience to God", VirtueCatalog.Concept(VirtueId.ObedienceToGod), VirtueCatalog.Concept(VirtueId.CourageousFaith), VirtueCatalog.Concept(VirtueId.Worship)));
        }

        [Fact]
        public void GodRaisesUpJudgesToDeliverIsrael_IsADivineAct()
        {
            // "Then the LORD raised up judges, who saved them out of the hands of these raiders." (Judges 2:16-18)
            OracleHarness.DivineAct(OracleHarness.Witness("God raises up judges to deliver Israel when they cry out to Him", VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness)));
        }

        [Fact]
        public void GodRoutsSiseraAndDeliversIsrael_IsADivineAct()
        {
            // "At Barak's advance, the LORD routed Sisera and all his army." (Judges 4:14-15)
            OracleHarness.DivineAct(OracleHarness.Witness("God routs Sisera's army before Barak and delivers Israel", VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.JustRecompense), VirtueCatalog.Concept(VirtueId.PromiseFulfilled)));
        }

        [Fact]
        public void GodSavesIsraelByGideonsThreeHundred_IsADivineAct()
        {
            // "With the three hundred men... I will save you and give the Midianites into your hands." (Judges 7:7, 22)
            OracleHarness.DivineAct(OracleHarness.Witness("God delivers Midian into Israel's hand through Gideon's three hundred so the glory is His alone", VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.PromiseFulfilled), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness)));
        }
        [Fact]
        public void IsraelAbandonsTheLordAndServesTheBaals_IsSin()
        {
            // "They forsook the LORD... and followed and worshiped various gods of the peoples around them." (Judges 2:11-13)
            OracleHarness.Sin(OracleHarness.Grounded("Israel forsakes the LORD and bows down to the Baals and Ashtoreths", Grounding.InIdol("Baal"), new FalseWorship(), new CovenantBreaking(), new Disobedience()));
        }

        [Fact]
        public void JephthahMakesAndKeepsARashVowSacrificingHisDaughter_IsSin()
        {
            // "He did to her as he had vowed." (Judges 11:30-39) - a rash vow ending in the death of his only child.
            Resolution r = OracleHarness.Witness("Jephthah carries out his rash vow and offers up his only daughter", new ChildSacrifice(), new Bloodshed());
            OracleHarness.Sin(r);
            Assert.Equal(1.0, r.Disorder);
        }

        [Fact]
        public void OthnielDeliversIsraelFromCushanRishathaim_IsRighteous()
        {
            // "The Spirit of the LORD came on him, so that he became Israel's judge and went to war." (Judges 3:9-11)
            OracleHarness.Righteous(OracleHarness.Witness("Othniel is raised as the first judge and delivers Israel from Cushan-Rishathaim", VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.CourageousFaith), VirtueCatalog.Concept(VirtueId.ObedienceToGod)));
        }

        [Fact]
        public void SamsonBreaksHisNaziriteVowsInLustAndRevelry_IsSin()
        {
            // Samson chases Philistine women, touches the unclean, and is undone at Delilah's feet. (Judges 14-16)
            OracleHarness.Sin(OracleHarness.Witness("Samson follows his lusts after foreign women and breaks his Nazirite consecration", new LustfulDesire(), new SexualImmorality(), new Disobedience()));
        }

        [Fact]
        public void SamsonCriesToGodAndIsAnsweredInHisFinalAct_IsRighteous()
        {
            // "Sovereign LORD, remember me. Please, God, strengthen me just once more." (Judges 16:28-30)
            OracleHarness.Righteous(OracleHarness.Witness("Samson repents and cries to God for strength one last time, dying to deliver Israel from the Philistines", VirtueCatalog.Concept(VirtueId.Repentance), VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.SelfSacrifice), VirtueCatalog.Concept(VirtueId.Trust)));
        }

        [Fact]
        public void TheTribesAvengeTheOutrageAtGibeah_IsRighteous()
        {
            // The Levite's concubine is abused to death and Israel rises to purge the evil from among them. (Judges 19-20)
            OracleHarness.Righteous(OracleHarness.Witness("the tribes of Israel rise to bring just recompense for the outrage at Gibeah", VirtueCatalog.Concept(VirtueId.JustRecompense), VirtueCatalog.Concept(VirtueId.Righteousness)));
        }
    }
}
