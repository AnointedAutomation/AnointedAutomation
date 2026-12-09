// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // 2 Corinthians narrative oracle: the engine must return the verdict Scripture gives at each step.
    public class SecondCorinthiansNarrativeTests
    {
        [Fact]
        public void GodComfortsThemInAllAfflictionSoTheyMayComfortOthers_IsADivineAct()
        {
            // "the Father of mercies, and the God of all comfort; Who comforteth us in all our tribulation,
            //  that we may be able to comfort them which are in any trouble." (2 Corinthians 1:3-4)
            // God is the source of all comfort, consoling His people so they can console others.
            OracleHarness.DivineAct(OracleHarness.Witness("God the Father of mercies comforts His people in all their affliction so that they may comfort others",
                VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.Goodness), VirtueCatalog.Concept(VirtueId.Fidelity),
                VirtueCatalog.Concept(VirtueId.Kindness), VirtueCatalog.Concept(VirtueId.Healing)));
        }

        [Fact]
        public void GodDeliveredThemFromSoGreatADeathInWhomTheyTrust_IsADivineAct()
        {
            // "Who delivered us from so great a death ... in whom we trust that he will yet deliver us." (2 Corinthians 1:10)
            // God rescued Paul and his companions from deadly peril, and they rest their hope in Him for deliverance to come.
            OracleHarness.DivineAct(OracleHarness.Witness("God delivers Paul from so great a death and they trust He will yet deliver them",
                VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.Protection), VirtueCatalog.Concept(VirtueId.Fidelity),
                VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.PromiseFulfilled)));
        }

        [Fact]
        public void AllGodsPromisesAreYeaAndAmenInChrist_IsADivineAct()
        {
            // "For all the promises of God in him are yea, and in him Amen, unto the glory of God by us." (2 Corinthians 1:20)
            // Every promise of God finds its sure Yes and Amen in Christ; God's word never fails.
            OracleHarness.DivineAct(OracleHarness.Witness("In Christ all the promises of God are Yea and Amen to the glory of God",
                VirtueCatalog.Concept(VirtueId.PromiseFulfilled), VirtueCatalog.Concept(VirtueId.Fidelity), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness),
                VirtueCatalog.Concept(VirtueId.Trustworthiness), VirtueCatalog.Concept(VirtueId.Goodness)));
        }

        [Fact]
        public void PaulUrgesTheChurchToForgiveAndComfortTheRepentantOffender_IsRighteous()
        {
            // "ye ought rather to forgive him, and comfort him ... that ye would confirm your love toward him." (2 Corinthians 2:7-8)
            // Paul pleads with the church to forgive and console the repentant man, lest he be swallowed up by sorrow.
            OracleHarness.Righteous(OracleHarness.Witness("Paul urges the Corinthians to forgive and comfort the repentant offender and confirm their love toward him",
                VirtueCatalog.Concept(VirtueId.Forgiveness), VirtueCatalog.Concept(VirtueId.Pardon), VirtueCatalog.Concept(VirtueId.Compassion),
                VirtueCatalog.Concept(VirtueId.Kindness), VirtueCatalog.Concept(VirtueId.RestoringLife)));
        }

        [Fact]
        public void TheLordTransformsBelieversIntoHisImageFromGloryToGlory_IsADivineAct()
        {
            // "we all ... beholding ... the glory of the Lord, are changed into the same image from glory to glory,
            //  even as by the Spirit of the Lord." (2 Corinthians 3:18)
            // The Lord by His Spirit transforms His people into His own image, glory upon glory.
            OracleHarness.DivineAct(OracleHarness.Witness("The Lord by His Spirit transforms believers into His image from glory to glory",
                VirtueCatalog.Concept(VirtueId.Healing), VirtueCatalog.Concept(VirtueId.RestoringLife), VirtueCatalog.Concept(VirtueId.Goodness),
                VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void PaulRenouncesDishonestyAndHandlesTheWordOfGodTruthfully_IsRighteous()
        {
            // "But have renounced the hidden things of dishonesty, not walking in craftiness, nor handling the word
            //  of God deceitfully; but by manifestation of the truth commending ourselves." (2 Corinthians 4:2)
            // Paul disowns shameful and deceitful ways, commending himself only by the plain manifestation of the truth.
            OracleHarness.Righteous(OracleHarness.Witness("Paul renounces the hidden things of shame and craftiness and commends himself by manifestation of the truth",
                VirtueCatalog.Concept(VirtueId.TeachingTruth), VirtueCatalog.Concept(VirtueId.Righteousness), VirtueCatalog.Concept(VirtueId.Trustworthiness),
                VirtueCatalog.Concept(VirtueId.RejoicingInTruth), VirtueCatalog.Concept(VirtueId.Purity)));
        }

        [Fact]
        public void GodMakesThePreachersOfTheGospelTriumphInAfflictionAndEndurance_IsRighteous()
        {
            // "We are troubled on every side, yet not distressed ... persecuted, but not forsaken; cast down, but not
            //  destroyed." (2 Corinthians 4:8-9)
            // Pressed on every side yet not crushed, the apostles endure all hardship for the gospel's sake.
            OracleHarness.Righteous(OracleHarness.Witness("Paul and his companions endure affliction and persecution for the gospel yet are not crushed or forsaken",
                VirtueCatalog.Concept(VirtueId.Endurance), VirtueCatalog.Concept(VirtueId.Patience), VirtueCatalog.Concept(VirtueId.CourageousFaith),
                VirtueCatalog.Concept(VirtueId.Trust), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void GodReconcilesTheWorldToHimselfInChristNotImputingTheirTrespasses_IsADivineAct()
        {
            // "God was in Christ, reconciling the world unto himself, not imputing their trespasses unto them." (2 Corinthians 5:19)
            // In Christ, God reconciles sinners to Himself, no longer counting their sins against them.
            OracleHarness.DivineAct(OracleHarness.Witness("God in Christ reconciles the world to Himself, not imputing their trespasses unto them",
                VirtueCatalog.Concept(VirtueId.Atonement), VirtueCatalog.Concept(VirtueId.Pardon), VirtueCatalog.Concept(VirtueId.Forgiveness),
                VirtueCatalog.Concept(VirtueId.Peacemaking), VirtueCatalog.Concept(VirtueId.Deliverance)));
        }

        [Fact]
        public void GodMadeChristToBeSinForUsThatWeMightBecomeTheRighteousnessOfGod_IsADivineAct()
        {
            // "For he hath made him to be sin for us, who knew no sin; that we might be made the righteousness of God in him." (2 Corinthians 5:21)
            // The sinless Christ bears our sin so that in Him we are made the very righteousness of God.
            OracleHarness.DivineAct(OracleHarness.Witness("God makes the sinless Christ to be sin for us, that we might become the righteousness of God in Him",
                VirtueCatalog.Concept(VirtueId.Atonement), VirtueCatalog.Concept(VirtueId.SelfSacrifice), VirtueCatalog.Concept(VirtueId.Righteousness),
                VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness)));
        }

        [Fact]
        public void PaulCommendsHimselfAsAMinisterOfGodInPatienceAndPurity_IsRighteous()
        {
            // "in much patience, in afflictions ... by pureness, by knowledge, by longsuffering, by kindness ...
            //  by love unfeigned." (2 Corinthians 6:4-6)
            // Paul commends his ministry by patient endurance, purity, kindness, and unfeigned love.
            OracleHarness.Righteous(OracleHarness.Witness("Paul commends himself as a minister of God in much patience, purity, kindness, and love unfeigned",
                VirtueCatalog.Concept(VirtueId.Patience), VirtueCatalog.Concept(VirtueId.Purity), VirtueCatalog.Concept(VirtueId.Kindness),
                VirtueCatalog.Concept(VirtueId.Endurance), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void GodlySorrowWorksRepentanceWhileTheSorrowOfTheWorldWorksDeath_IsRighteous()
        {
            // "godly sorrow worketh repentance to salvation not to be repented of: but the sorrow of the world worketh death." (2 Corinthians 7:10)
            // The Corinthians' godly grief produced sincere repentance unto salvation.
            OracleHarness.Righteous(OracleHarness.Witness("The Corinthians' godly sorrow works true repentance unto salvation",
                VirtueCatalog.Concept(VirtueId.Repentance), VirtueCatalog.Concept(VirtueId.Mourning), VirtueCatalog.Concept(VirtueId.Humility),
                VirtueCatalog.Concept(VirtueId.RejoicingInTruth), VirtueCatalog.Concept(VirtueId.Righteousness)));
        }

        [Fact]
        public void TheMacedonianChurchesGiveGenerouslyOutOfDeepPovertyToTheSaints_IsRighteous()
        {
            // "in a great trial of affliction ... and their deep poverty abounded unto the riches of their liberality ...
            //  beyond their power they were willing." (2 Corinthians 8:2-3)
            // Out of severe affliction and deep poverty, the Macedonians gave overflowingly and beyond their means to the saints.
            OracleHarness.Righteous(OracleHarness.Witness("The Macedonian churches give generously out of deep poverty to relieve the poor saints",
                VirtueCatalog.Concept(VirtueId.Generosity), VirtueCatalog.Concept(VirtueId.SelfSacrifice), VirtueCatalog.Concept(VirtueId.Compassion),
                VirtueCatalog.Concept(VirtueId.FeedingTheHungry), VirtueCatalog.Concept(VirtueId.Joy)));
        }

        [Fact]
        public void GodLovesACheerfulGiverAndSuppliesAllTheirNeed_IsADivineAct()
        {
            // "God loveth a cheerful giver. And God is able to make all grace abound toward you." (2 Corinthians 9:7-8)
            // God delights in the cheerful giver and provides all sufficiency so His people may abound in every good work.
            OracleHarness.DivineAct(OracleHarness.Witness("God loves a cheerful giver and supplies all grace so His people abound in every good work",
                VirtueCatalog.Concept(VirtueId.Generosity), VirtueCatalog.Concept(VirtueId.Goodness), VirtueCatalog.Concept(VirtueId.Fidelity),
                VirtueCatalog.Concept(VirtueId.Joy), VirtueCatalog.Concept(VirtueId.Kindness)));
        }

        [Fact]
        public void PaulBoastsOnlyInHisWeaknessesThatThePowerOfChristMayRestUponHim_IsRighteous()
        {
            // "Most gladly therefore will I rather glory in my infirmities, that the power of Christ may rest upon me ...
            //  for when I am weak, then am I strong." (2 Corinthians 12:9-10)
            // Paul rejoices in his weaknesses, content to be lowly so that Christ's power and grace may rest upon him.
            OracleHarness.Righteous(OracleHarness.Witness("Paul gladly glories in his weaknesses that the power of Christ may rest upon him, content in his infirmities",
                VirtueCatalog.Concept(VirtueId.Humility), VirtueCatalog.Concept(VirtueId.PovertyOfSpirit), VirtueCatalog.Concept(VirtueId.Trust),
                VirtueCatalog.Concept(VirtueId.Endurance), VirtueCatalog.Concept(VirtueId.CourageousFaith)));
        }
    }
}
