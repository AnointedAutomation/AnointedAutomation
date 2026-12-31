// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Leviticus narrative oracle: the engine must return the verdict Scripture gives at each step.
    public class LeviticusNarrativeTests
    {

        [Fact]
        public void AaronAndSonsObeyTheOrdinationCommand_IsRighteous()
        {
            // "Aaron and his sons did all the things the LORD commanded through Moses." (Leviticus 8:36)
            OracleHarness.Righteous(OracleHarness.Witness("Aaron and his sons obey the ordination",
                VirtueCatalog.Concept(VirtueId.ObedienceToGod), VirtueCatalog.Concept(VirtueId.Worship), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void BlasphemingTheNameOfTheLord_IsSin()
        {
            // The son of an Israelite woman "blasphemed the Name with a curse." (Leviticus 24:11-16)
            OracleHarness.Sin(OracleHarness.Witness("blaspheming the Name of the LORD",
                new Blasphemy(), new MisusingGodsName()));
        }

        [Fact]
        public void DishonestWeightsAndMeasures_IsSin()
        {
            // "Do not use dishonest standards ... use honest scales and honest weights." (Leviticus 19:35-36)
            OracleHarness.Sin(OracleHarness.Witness("using dishonest scales and weights",
                new Lying(), new Wrongdoing(), new WithholdingWhatIsDue()));
        }

        [Fact]
        public void HoldingAGrudgeAndSeekingRevenge_IsSin()
        {
            // "Do not seek revenge or bear a grudge." (Leviticus 19:18a)
            OracleHarness.Sin(OracleHarness.Witness("seeking revenge and bearing a grudge",
                new Grudge(), new Unforgiveness()));
        }

        [Fact]
        public void LeavingGleaningsForThePoor_IsRighteous()
        {
            // "Leave them for the poor and the foreigner." (Leviticus 19:9-10)
            OracleHarness.Righteous(OracleHarness.Witness("leaving the gleanings for the poor and the foreigner",
                VirtueCatalog.Concept(VirtueId.Generosity), VirtueCatalog.Concept(VirtueId.FeedingTheHungry), VirtueCatalog.Concept(VirtueId.HonoringTheVulnerable)));
        }

        [Fact]
        public void LoveYourNeighborAsYourself_IsRighteous()
        {
            // "Love your neighbor as yourself. I am the LORD." (Leviticus 19:18)
            OracleHarness.Righteous(OracleHarness.Witness("love your neighbor as yourself",
                VirtueCatalog.Concept(VirtueId.Kindness), VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.Forgiveness)));
        }

        [Fact]
        public void NadabAndAbihuOfferStrangeFire_IsSin()
        {
            // They offered "unauthorized fire ... contrary to his command." (Leviticus 10:1-2)
            OracleHarness.Sin(OracleHarness.Witness("Nadab and Abihu offer unauthorized fire",
                new Disobedience(), new Defiance()));
        }

        [Fact]
        public void OfferingChildrenToMolech_IsSin()
        {
            // "Do not give any of your children to be sacrificed to Molek." (Leviticus 18:21; 20:2)
            Resolution r = OracleHarness.Witness("giving children to Molek",
                new ChildSacrifice(), new FalseWorship(), new Bloodshed());

            OracleHarness.Sin(r);
            Assert.Equal(1.0, r.Disorder);
        }

        [Fact]
        public void RisingBeforeTheElderly_HonorsTheVulnerable_IsRighteous()
        {
            // "Stand up in the presence of the aged, show respect for the elderly." (Leviticus 19:32)
            OracleHarness.Righteous(OracleHarness.Witness("standing in honor of the aged",
                VirtueCatalog.Concept(VirtueId.HonoringTheVulnerable), VirtueCatalog.Concept(VirtueId.Kindness)));
        }
        [Fact]
        public void TheBurntOffering_ForAtonement_IsRighteous()
        {
            // The sacrifice is offered "to make atonement for him." (Leviticus 1:3-4)
            OracleHarness.Righteous(OracleHarness.Witness("the burnt offering for atonement",
                VirtueCatalog.Concept(VirtueId.Atonement), VirtueCatalog.Concept(VirtueId.Worship), VirtueCatalog.Concept(VirtueId.ObedienceToGod)));
        }

        [Fact]
        public void TheDayOfAtonementScapegoat_IsRighteous()
        {
            // The goat "carry on itself all their sins ... atonement is made for you." (Leviticus 16:21-30)
            OracleHarness.Righteous(OracleHarness.Witness("the Day of Atonement, the scapegoat bears Israel's sin",
                VirtueCatalog.Concept(VirtueId.Atonement), VirtueCatalog.Concept(VirtueId.Pardon), VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.SelfSacrifice)));
        }

        [Fact]
        public void TheLordsGloryConsumesTheOffering_IsADivineAct()
        {
            // "Fire came out from the presence of the LORD and consumed the burnt offering." (Leviticus 9:23-24)
            OracleHarness.DivineAct(OracleHarness.Witness("the glory of the LORD accepts the offering",
                VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.Righteousness), VirtueCatalog.Concept(VirtueId.PromiseFulfilled)));
        }

        [Fact]
        public void TheSinOfferingForUnintentionalSin_IsRighteous()
        {
            // The priest "shall make atonement for them, and they will be forgiven." (Leviticus 4:20)
            OracleHarness.Righteous(OracleHarness.Witness("the sin offering brings forgiveness",
                VirtueCatalog.Concept(VirtueId.Atonement), VirtueCatalog.Concept(VirtueId.Repentance), VirtueCatalog.Concept(VirtueId.Pardon)));
        }

        [Fact]
        public void TheYearOfJubileeReleasesTheCaptive_IsRighteous()
        {
            // "Proclaim liberty throughout the land ... each of you is to return to your property." (Leviticus 25:10)
            OracleHarness.Righteous(OracleHarness.Witness("the Jubilee proclaims liberty and restores the poor",
                VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.JustRecompense), VirtueCatalog.Concept(VirtueId.Generosity), VirtueCatalog.Concept(VirtueId.HonoringTheVulnerable)));
        }
    }
}
