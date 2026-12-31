// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // 2 Thessalonians narrative oracle: the engine must return the verdict Scripture gives at each step.
    public class SecondThessaloniansNarrativeTests
    {

        [Fact]
        public void GodChoseThemForSalvationThroughSanctificationOfTheSpirit_IsADivineAct()
        {
            // "God chose you ... to be saved, through sanctification by the Spirit and belief in the truth." (2 Thessalonians 2:13)
            OracleHarness.DivineAct(OracleHarness.Witness("God chooses them for salvation through sanctification and belief in the truth", VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.RejoicingInTruth), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness)));
        }

        [Fact]
        public void GodComfortsTheirHeartsAndEstablishesThemInEveryGoodWork_IsADivineAct()
        {
            // "Comfort your hearts and establish them in every good work and word." (2 Thessalonians 2:16-17)
            OracleHarness.DivineAct(OracleHarness.Witness("God comforts their hearts and establishes them in every good work", VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.Goodness), VirtueCatalog.Concept(VirtueId.Protection)));
        }

        [Fact]
        public void GodFulfillsEveryGoodResolveAndWorkOfFaith_IsADivineAct()
        {
            // "That our God ... may fulfill every resolve for good and every work of faith by his power." (2 Thessalonians 1:11-12)
            OracleHarness.DivineAct(OracleHarness.Witness("God fulfills every good resolve and work of faith by his power", VirtueCatalog.Concept(VirtueId.PromiseFulfilled), VirtueCatalog.Concept(VirtueId.Goodness), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void GodGrantsReliefToTheAfflictedWhenChristIsRevealed_IsADivineAct()
        {
            // "To grant relief to you who are afflicted ... when the Lord Jesus is revealed from heaven." (2 Thessalonians 1:7)
            OracleHarness.DivineAct(OracleHarness.Witness("the Lord Jesus is revealed from heaven and rescues his afflicted people", VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.Protection), VirtueCatalog.Concept(VirtueId.PromiseFulfilled)));
        }

        [Fact]
        public void GodRepaysWithAfflictionThoseWhoAfflictTheChurch_IsADivineAct()
        {
            // "God considers it just to repay with affliction those who afflict you ... this is evidence of the righteous judgment of God." (2 Thessalonians 1:5-6)
            OracleHarness.DivineAct(OracleHarness.Witness("God justly repays the afflicters and grants relief to the afflicted", VirtueCatalog.Concept(VirtueId.JustRecompense), VirtueCatalog.Concept(VirtueId.Righteousness), VirtueCatalog.Concept(VirtueId.Deliverance)));
        }

        [Fact]
        public void PaulWorkedNightAndDaySoAsNotToBurdenAnyone_IsRighteous()
        {
            // "With toil and labor we worked night and day, that we might not be a burden to any of you." (2 Thessalonians 3:8)
            OracleHarness.Righteous(OracleHarness.Witness("Paul labors night and day to burden no one and to set an example", VirtueCatalog.Concept(VirtueId.SelfSacrifice), VirtueCatalog.Concept(VirtueId.Generosity), VirtueCatalog.Concept(VirtueId.SelfControl)));
        }

        [Fact]
        public void TheBelieversDoNotGrowWearyInDoingGood_IsRighteous()
        {
            // "As for you, brothers, do not grow weary in doing good." (2 Thessalonians 3:13)
            OracleHarness.Righteous(OracleHarness.Witness("the believers persevere in doing good and do not grow weary", VirtueCatalog.Concept(VirtueId.Goodness), VirtueCatalog.Concept(VirtueId.Endurance), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void TheIdleBusybodiesWhoWillNotWork_IsSin()
        {
            // "Some who walk among you in idleness, not busy at work, but busybodies." (2 Thessalonians 3:11)
            OracleHarness.Sin(OracleHarness.Witness("certain men live in idleness, refusing to work and meddling as busybodies", new Laziness(), new Disobedience(), new Chaos()));
        }
        [Fact]
        public void TheirFaithGrowsAndTheirLoveAbounds_IsRighteous()
        {
            // "Your faith is growing abundantly, and the love of every one of you for one another is increasing." (2 Thessalonians 1:3)
            OracleHarness.Righteous(OracleHarness.Witness("the church grows in faith and abounding love for one another", VirtueCatalog.Concept(VirtueId.Fidelity), VirtueCatalog.Concept(VirtueId.Kindness), VirtueCatalog.Concept(VirtueId.Compassion)));
        }

        [Fact]
        public void TheLawlessOneWorksFalseSignsAndDeceivesThePerishing_IsSin()
        {
            // "The lawless one ... with all power and false signs and wonders, and with all wicked deception." (2 Thessalonians 2:9-10)
            OracleHarness.Sin(OracleHarness.Grounded("the lawless one works false signs and wicked deception against the perishing", Grounding.InIdol("Satan"), new Lying(), new Lawlessness(), new Sorcery()));
        }

        [Fact]
        public void TheLordIsFaithfulAndGuardsThemFromTheEvilOne_IsADivineAct()
        {
            // "The Lord is faithful. He will establish you and guard you against the evil one." (2 Thessalonians 3:3)
            OracleHarness.DivineAct(OracleHarness.Witness("the faithful Lord establishes and guards them from the evil one", VirtueCatalog.Concept(VirtueId.Fidelity), VirtueCatalog.Concept(VirtueId.Protection), VirtueCatalog.Concept(VirtueId.Trustworthiness)));
        }

        [Fact]
        public void TheLordJesusSlaysTheLawlessOneWithTheBreathOfHisMouth_IsADivineAct()
        {
            // "The Lord Jesus will kill with the breath of his mouth and bring to nothing by the appearance of his coming." (2 Thessalonians 2:8)
            OracleHarness.DivineAct(OracleHarness.Witness("the Lord Jesus destroys the lawless one and overthrows his rebellion", VirtueCatalog.Concept(VirtueId.JustRecompense), VirtueCatalog.Concept(VirtueId.Righteousness), VirtueCatalog.Concept(VirtueId.Deliverance)));
        }

        [Fact]
        public void TheLordOfPeaceGivesThemPeaceAtAllTimes_IsADivineAct()
        {
            // "Now may the Lord of peace himself give you peace at all times in every way." (2 Thessalonians 3:16)
            OracleHarness.DivineAct(OracleHarness.Witness("the Lord of peace himself grants them peace at all times in every way", VirtueCatalog.Concept(VirtueId.Peace), VirtueCatalog.Concept(VirtueId.Goodness), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void TheManOfLawlessnessExaltsHimselfAboveGod_IsSin()
        {
            // "The man of lawlessness ... opposes and exalts himself against every so-called god ... proclaiming himself to be God." (2 Thessalonians 2:3-4)
            OracleHarness.Sin(OracleHarness.Grounded("the man of lawlessness exalts himself above God and claims to be God", Grounding.InIdol("self"), new Lawlessness(), new SelfExaltation(), new Blasphemy(), new Defiance()));
        }

        [Fact]
        public void TheyEndurePersecutionsAndAfflictionsWithSteadfastness_IsRighteous()
        {
            // "Your steadfastness and faith in all your persecutions and in the afflictions that you are enduring." (2 Thessalonians 1:4)
            OracleHarness.Righteous(OracleHarness.Witness("the believers endure persecution with steadfast faith", VirtueCatalog.Concept(VirtueId.Endurance), VirtueCatalog.Concept(VirtueId.Fidelity), VirtueCatalog.Concept(VirtueId.CourageousFaith)));
        }
    }
}
