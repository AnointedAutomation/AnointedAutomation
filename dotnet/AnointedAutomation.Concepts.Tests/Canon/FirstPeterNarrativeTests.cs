// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // 1 Peter narrative oracle: the engine must return the verdict Scripture gives at each step.
    public class FirstPeterNarrativeTests
    {

        [Fact]
        public void BelieversAreToBeHolyAndSelfControlledAsGodIsHoly_IsRighteous()
        {
            // "be holy in all your conduct ... preparing your minds for action, and being sober-minded." (1 Peter 1:13-16)
            OracleHarness.Righteous(OracleHarness.Witness("the believer girds up his mind, stays sober and self-controlled, and is holy in all conduct as God is holy", VirtueCatalog.Concept(VirtueId.SelfControl), VirtueCatalog.Concept(VirtueId.Purity), VirtueCatalog.Concept(VirtueId.ObedienceToGod)));
        }

        [Fact]
        public void BelieversGiveAGentleAndReverentDefenseOfTheirHope_IsRighteous()
        {
            // "always being prepared to make a defense ... yet do it with gentleness and respect." (1 Peter 3:15)
            OracleHarness.Righteous(OracleHarness.Witness("the believer makes a defense for the hope within him with gentleness and reverence, keeping a good conscience", VirtueCatalog.Concept(VirtueId.CourageousFaith), VirtueCatalog.Concept(VirtueId.Gentleness), VirtueCatalog.Concept(VirtueId.TeachingTruth)));
        }

        [Fact]
        public void BelieversHumbleThemselvesAndCastTheirAnxietyOnGod_IsRighteous()
        {
            // "Humble yourselves ... under the mighty hand of God ... casting all your anxieties on him." (1 Peter 5:6-7)
            OracleHarness.Righteous(OracleHarness.Witness("the believers humble themselves under God's mighty hand and cast all their anxiety on Him, trusting that He cares for them", VirtueCatalog.Concept(VirtueId.Humility), VirtueCatalog.Concept(VirtueId.Trust), VirtueCatalog.Concept(VirtueId.ObedienceToGod)));
        }

        [Fact]
        public void BelieversLoveOneAnotherEarnestlyFromAPureHeart_IsRighteous()
        {
            // "love one another earnestly from a pure heart, since you have been born again." (1 Peter 1:22)
            OracleHarness.Righteous(OracleHarness.Witness("having purified their souls by obedience to the truth, the believers love one another earnestly from a pure heart", VirtueCatalog.Concept(VirtueId.Kindness), VirtueCatalog.Concept(VirtueId.Purity), VirtueCatalog.Concept(VirtueId.ObedienceToGod)));
        }

        [Fact]
        public void BelieversRejoiceWithJoyInTrialsThatTestTheirFaith_IsRighteous()
        {
            // "you rejoice ... though now for a little while ... you have been grieved by various trials, so that the tested genuineness of your faith ..." (1 Peter 1:6-7)
            OracleHarness.Righteous(OracleHarness.Witness("the believers rejoice with inexpressible joy while their faith is tested and proven genuine through trials", VirtueCatalog.Concept(VirtueId.Joy), VirtueCatalog.Concept(VirtueId.Endurance), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void BelieversShowEarnestLoveAndHospitalityWithoutGrumbling_IsRighteous()
        {
            // "keep loving one another earnestly ... Show hospitality to one another without grumbling." (1 Peter 4:8-9)
            OracleHarness.Righteous(OracleHarness.Witness("the believers keep loving one another earnestly and show hospitality without grumbling, covering a multitude of sins", VirtueCatalog.Concept(VirtueId.Kindness), VirtueCatalog.Concept(VirtueId.Hospitality), VirtueCatalog.Concept(VirtueId.Forgiveness)));
        }

        [Fact]
        public void ChristBoreOurSinsOnTheTreeAndByHisWoundsWeAreHealed_IsADivineAct()
        {
            // "He himself bore our sins in his body on the tree ... By his wounds you have been healed." (1 Peter 2:24-25)
            OracleHarness.DivineAct(OracleHarness.Witness("Christ bears our sins in His body on the tree, suffering for the unrighteous, so that by His wounds we are healed and returned to the Shepherd", VirtueCatalog.Concept(VirtueId.SelfSacrifice), VirtueCatalog.Concept(VirtueId.Atonement), VirtueCatalog.Concept(VirtueId.Healing), VirtueCatalog.Concept(VirtueId.RestoringLife)));
        }

        [Fact]
        public void ChristCommittedNoSinAndDidNotRevileWhenReviled_IsADivineAct()
        {
            // "He committed no sin, neither was deceit found in his mouth. When he was reviled, he did not revile in return." (1 Peter 2:22-23)
            OracleHarness.DivineAct(OracleHarness.Witness("Christ commits no sin and no deceit, and when reviled He does not revile but entrusts Himself to the righteous Judge", VirtueCatalog.Concept(VirtueId.Righteousness), VirtueCatalog.Concept(VirtueId.Patience), VirtueCatalog.Concept(VirtueId.SelfControl)));
        }

        [Fact]
        public void DoNotRepayEvilForEvilButBlessInstead_IsRighteous()
        {
            // "Do not repay evil for evil or reviling for reviling, but on the contrary, bless." (1 Peter 3:8-9)
            OracleHarness.Righteous(OracleHarness.Witness("the believers do not repay evil for evil but show unity, sympathy, tender hearts, and bless those who revile them", VirtueCatalog.Concept(VirtueId.Forgiveness), VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.Peacemaking), VirtueCatalog.Concept(VirtueId.Gentleness)));
        }

        [Fact]
        public void EachServesWithTheGiftReceivedAsGoodStewardsOfGrace_IsRighteous()
        {
            // "As each has received a gift, use it to serve one another, as good stewards of God's varied grace." (1 Peter 4:10-11)
            OracleHarness.Righteous(OracleHarness.Witness("each believer uses the gift received to serve others as a good steward of God's grace, that God may be glorified", VirtueCatalog.Concept(VirtueId.Generosity), VirtueCatalog.Concept(VirtueId.Fidelity), VirtueCatalog.Concept(VirtueId.Goodness)));
        }

        [Fact]
        public void EldersShepherdTheFlockHumblyNotForShamefulGain_IsRighteous()
        {
            // "shepherd the flock of God ... not for shameful gain, but eagerly; not domineering ... but being examples." (1 Peter 5:2-3)
            OracleHarness.Righteous(OracleHarness.Witness("the elders willingly shepherd God's flock, not for shameful gain nor lording it over them, but as humble examples", VirtueCatalog.Concept(VirtueId.Protection), VirtueCatalog.Concept(VirtueId.Humility), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness)));
        }
        [Fact]
        public void GodBegetsUsAgainToALivingHopeByTheResurrection_IsADivineAct()
        {
            // "he has caused us to be born again to a living hope through the resurrection of Jesus Christ." (1 Peter 1:3-5)
            OracleHarness.DivineAct(OracleHarness.Witness("God in His great mercy begets believers again to a living hope, raising Christ and guarding an imperishable inheritance", VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.RestoringLife), VirtueCatalog.Concept(VirtueId.Deliverance)));
        }

        [Fact]
        public void GodHimselfRestoresAndStrengthensThoseWhoSufferAWhile_IsADivineAct()
        {
            // "the God of all grace ... will himself restore, confirm, strengthen, and establish you." (1 Peter 5:10)
            OracleHarness.DivineAct(OracleHarness.Witness("the God of all grace Himself restores, confirms, strengthens, and establishes the believers after they have suffered a little while", VirtueCatalog.Concept(VirtueId.RestoringLife), VirtueCatalog.Concept(VirtueId.Healing), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.Goodness)));
        }

        [Fact]
        public void LiveNoLongerInDebaucheryDrunkennessAndLawlessIdolatry_IsSin()
        {
            // "the time that is past suffices for ... living in sensuality, passions, drunkenness, orgies, drinking parties, and lawless idolatry." (1 Peter 4:3)
            OracleHarness.Sin(OracleHarness.Witness("the Gentiles spend their days in sensuality, drunkenness, carousing, and lawless idolatry", new Debauchery(), new Drunkenness(), new Carousing(), new FalseWorship()));
        }

        [Fact]
        public void PutAwayMaliceDeceitHypocrisyEnvyAndSlander_IsSin()
        {
            // "put away all malice and all deceit and hypocrisy and envy and all slander." (1 Peter 2:1)
            OracleHarness.Sin(OracleHarness.Witness("the flesh clings to malice and deceit and envy and slander against the brethren", new Malice(), new Lying(), new EnvyOfNeighbor(), new Slander()));
        }

        [Fact]
        public void RansomedByThePreciousBloodOfChristTheUnblemishedLamb_IsADivineAct()
        {
            // "you were ransomed ... with the precious blood of Christ, like that of a lamb without blemish." (1 Peter 1:18-19)
            OracleHarness.DivineAct(OracleHarness.Witness("Christ the unblemished Lamb ransoms His people by His own precious blood, foreknown before the foundation of the world", VirtueCatalog.Concept(VirtueId.SelfSacrifice), VirtueCatalog.Concept(VirtueId.Atonement), VirtueCatalog.Concept(VirtueId.Deliverance)));
        }

        [Fact]
        public void ServantsEndureUnjustSufferingPatientlyDoingGood_IsRighteous()
        {
            // "if when you do good and suffer for it you endure, this is a gracious thing in the sight of God." (1 Peter 2:18-20)
            OracleHarness.Righteous(OracleHarness.Witness("the servant submits and patiently endures unjust suffering while continuing to do good, which is gracious before God", VirtueCatalog.Concept(VirtueId.Patience), VirtueCatalog.Concept(VirtueId.Endurance), VirtueCatalog.Concept(VirtueId.Goodness), VirtueCatalog.Concept(VirtueId.Humility)));
        }

        [Fact]
        public void TheChosenPeopleProclaimTheExcellenciesOfGodInWorship_IsRighteous()
        {
            // "a chosen race, a royal priesthood ... that you may proclaim the excellencies of him who called you." (1 Peter 2:9)
            OracleHarness.Righteous(OracleHarness.Witness("the chosen royal priesthood proclaims the excellencies of God who called them out of darkness into His marvelous light", VirtueCatalog.Concept(VirtueId.Worship), VirtueCatalog.Concept(VirtueId.RejoicingInTruth), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }
    }
}
