// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Ruth narrative oracle: the engine must return the verdict Scripture gives at each step.
    public class RuthNarrativeTests
    {
        [Fact]
        public void RuthClingsToNaomi_IsRighteous()
        {
            // "Where you go I will go ... your people shall be my people, and your God my God." (Ruth 1:16-17)
            // Covenant-loyal love (hesed) of the Moabite widow to her bereaved mother-in-law.
            OracleHarness.Righteous(OracleHarness.Witness("Ruth refuses to leave Naomi",
                VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.SelfSacrifice), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void RuthForsakesHerGodsToTrustTheLordOfIsrael_IsRighteous()
        {
            // "Your God shall be my God." (Ruth 1:16) Ruth turns from the idols of Moab to the Lord. (Ruth 2:12)
            // She comes "to take refuge under the wings" of the God of Israel.
            OracleHarness.Righteous(OracleHarness.Witness("Ruth takes refuge under the wings of Israel's God",
                VirtueCatalog.Concept(VirtueId.Worship), VirtueCatalog.Concept(VirtueId.Trust), VirtueCatalog.Concept(VirtueId.ObedienceToGod), VirtueCatalog.Concept(VirtueId.CourageousFaith)));
        }

        [Fact]
        public void NaomiBlessesHerDaughtersInLaw_IsRighteous()
        {
            // "May the LORD deal kindly with you, as you have dealt with the dead and with me." (Ruth 1:8-9)
            // Naomi releases Orpah and Ruth back to their kin, blessing them with kindness.
            OracleHarness.Righteous(OracleHarness.Witness("Naomi blesses Orpah and Ruth",
                VirtueCatalog.Concept(VirtueId.Kindness), VirtueCatalog.Concept(VirtueId.Generosity), VirtueCatalog.Concept(VirtueId.Compassion)));
        }

        [Fact]
        public void RuthGleansToFeedNaomi_IsRighteous()
        {
            // Ruth goes to glean grain to feed herself and the widow Naomi. (Ruth 2:2,18)
            // Humble labor that feeds the hungry vulnerable.
            OracleHarness.Righteous(OracleHarness.Witness("Ruth gleans grain for Naomi",
                VirtueCatalog.Concept(VirtueId.SelfSacrifice), VirtueCatalog.Concept(VirtueId.FeedingTheHungry), VirtueCatalog.Concept(VirtueId.Humility), VirtueCatalog.Concept(VirtueId.Endurance)));
        }

        [Fact]
        public void BoazShowsFavorAndProtectionToTheForeignWidow_IsRighteous()
        {
            // Boaz lets Ruth glean, gives her drink, orders his men not to touch her. (Ruth 2:8-9,14-16)
            // Kindness, protection, and provision to a defenseless foreign widow.
            OracleHarness.Righteous(OracleHarness.Witness("Boaz protects and provides for Ruth in his field",
                VirtueCatalog.Concept(VirtueId.Kindness), VirtueCatalog.Concept(VirtueId.Protection), VirtueCatalog.Concept(VirtueId.Generosity),
                VirtueCatalog.Concept(VirtueId.GivingDrink), VirtueCatalog.Concept(VirtueId.HonoringTheVulnerable), VirtueCatalog.Concept(VirtueId.DefendingTheWeak)));
        }

        [Fact]
        public void BoazBlessesRuthInTheNameOfTheLord_IsRighteous()
        {
            // "The LORD repay you for what you have done ... under whose wings you have come to take refuge." (Ruth 2:12)
            // Boaz commends her covenant loyalty and blesses her in God's name.
            OracleHarness.Righteous(OracleHarness.Witness("Boaz blesses Ruth for her loyal love",
                VirtueCatalog.Concept(VirtueId.Kindness), VirtueCatalog.Concept(VirtueId.RejoicingInTruth), VirtueCatalog.Concept(VirtueId.Worship), VirtueCatalog.Concept(VirtueId.Goodness)));
        }

        [Fact]
        public void RuthAppealsToBoazAsKinsmanRedeemerAtTheThreshingFloor_IsRighteous()
        {
            // "Spread your wings over your servant, for you are a redeemer." (Ruth 3:9)
            // A chaste, faithful appeal for covenant redemption, made in trust and humility.
            OracleHarness.Righteous(OracleHarness.Witness("Ruth asks Boaz to act as kinsman-redeemer",
                VirtueCatalog.Concept(VirtueId.Humility), VirtueCatalog.Concept(VirtueId.Trust), VirtueCatalog.Concept(VirtueId.Purity), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness)));
        }

        [Fact]
        public void BoazPraisesRuthsKindnessAndProtectsHerHonor_IsRighteous()
        {
            // "This last kindness is greater than the first ... all my people know you are a worthy woman." (Ruth 3:10-14)
            // Boaz guards her reputation and vows to do the kinsman's part.
            OracleHarness.Righteous(OracleHarness.Witness("Boaz honors Ruth and guards her at the threshing floor",
                VirtueCatalog.Concept(VirtueId.Kindness), VirtueCatalog.Concept(VirtueId.Protection), VirtueCatalog.Concept(VirtueId.Purity), VirtueCatalog.Concept(VirtueId.SelfControl), VirtueCatalog.Concept(VirtueId.Trustworthiness)));
        }

        [Fact]
        public void BoazRedeemsTheFieldAndTakesRuthAsWife_IsRighteous()
        {
            // At the gate Boaz redeems Elimelech's land and takes Ruth to wife, raising up the dead man's name. (Ruth 4:9-10)
            // Just, lawful covenant redemption of the widow and the inheritance.
            OracleHarness.Righteous(OracleHarness.Witness("Boaz redeems the inheritance and marries Ruth",
                VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.JustRecompense), VirtueCatalog.Concept(VirtueId.Righteousness),
                VirtueCatalog.Concept(VirtueId.HonoringTheVulnerable), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void TheLordGivesRuthConceptionAndAChild_IsADivineAct()
        {
            // "The LORD gave her conception, and she bore a son." (Ruth 4:13)
            // God's own act of restoring life and fruitfulness to the household.
            OracleHarness.DivineAct(OracleHarness.Witness("The LORD gives Ruth conception",
                VirtueCatalog.Concept(VirtueId.RestoringLife), VirtueCatalog.Concept(VirtueId.CreationOrder), VirtueCatalog.Concept(VirtueId.Goodness), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void ObedRestoresLifeToNaomiAndContinuesThePromisedLine_IsADivineAct()
        {
            // "He shall be to you a restorer of life ... Obed ... the father of Jesse, the father of David." (Ruth 4:15-17)
            // God restores the widow Naomi and preserves the Davidic/Messianic line.
            OracleHarness.DivineAct(OracleHarness.Witness("God restores Naomi's life and keeps the line of David",
                VirtueCatalog.Concept(VirtueId.RestoringLife), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.PromiseFulfilled), VirtueCatalog.Concept(VirtueId.Deliverance)));
        }
    }
}
