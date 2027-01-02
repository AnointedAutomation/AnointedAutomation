// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // John narrative oracle: the engine must return the verdict Scripture gives at each step.
    public class JohnNarrativeTests
    {

        [Fact]
        public void JesusDefendsTheWomanCaughtInAdulteryAndForgivesHer_IsADivineAct()
        {
            // "He that is without sin among you, let him first cast a stone ... Neither do I condemn thee: go, and sin no more." (John 8:3-11)
            // Christ silences her accusers and, refusing condemnation, releases the woman with mercy and a call to repent.
            OracleHarness.DivineAct(OracleHarness.Witness("Jesus shields the woman caught in adultery from stoning and tells her He does not condemn her, go and sin no more",
                VirtueCatalog.Concept(VirtueId.Pardon), VirtueCatalog.Concept(VirtueId.DefendingTheWeak), VirtueCatalog.Concept(VirtueId.Forgiveness),
                VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.Righteousness)));
        }

        [Fact]
        public void JesusFeedsTheFiveThousandFromFiveLoavesAndTwoFishes_IsADivineAct()
        {
            // "And Jesus took the loaves ... he distributed to the disciples ... and they were filled." (John 6:5-13)
            // Christ multiplies a boy's small meal to feed the multitude, with twelve baskets left over.
            OracleHarness.DivineAct(OracleHarness.Witness("Jesus feeds the five thousand from five barley loaves and two small fishes",
                VirtueCatalog.Concept(VirtueId.FeedingTheHungry), VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.Generosity),
                VirtueCatalog.Concept(VirtueId.CreationOrder), VirtueCatalog.Concept(VirtueId.Goodness)));
        }

        [Fact]
        public void JesusHealsTheManAtThePoolOfBethesdaOnTheSabbath_IsADivineAct()
        {
            // "Jesus saith unto him, Rise, take up thy bed, and walk. And immediately the man was made whole." (John 5:1-9)
            // Christ heals the man infirm thirty-eight years, restoring strength to one long abandoned.
            OracleHarness.DivineAct(OracleHarness.Witness("Jesus heals the man infirm thirty-eight years at the pool of Bethesda on the Sabbath",
                VirtueCatalog.Concept(VirtueId.Healing), VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.HonoringTheVulnerable),
                VirtueCatalog.Concept(VirtueId.RestoringLife), VirtueCatalog.Concept(VirtueId.Goodness)));
        }

        [Fact]
        public void JesusHealsTheManBornBlind_IsADivineAct()
        {
            // "He went his way therefore, and washed, and came seeing." (John 9:1-7)
            // Christ anoints the eyes of the man born blind and gives him sight, manifesting the works of God.
            OracleHarness.DivineAct(OracleHarness.Witness("Jesus anoints the eyes of the man born blind so that he washes and comes back seeing",
                VirtueCatalog.Concept(VirtueId.Healing), VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.RestoringLife),
                VirtueCatalog.Concept(VirtueId.HonoringTheVulnerable), VirtueCatalog.Concept(VirtueId.Goodness)));
        }

        [Fact]
        public void JesusLaysDownHisLifeOnTheCrossAndItIsFinished_IsADivineAct()
        {
            // "When Jesus therefore had received the vinegar, he said, It is finished: and ... gave up the ghost." (John 19:28-30)
            // The Lamb of God offers Himself wholly, completing the work of atonement for the sin of the world.
            OracleHarness.DivineAct(OracleHarness.Witness("Jesus lays down His life on the cross, declares It is finished, and gives up His spirit",
                VirtueCatalog.Concept(VirtueId.SelfSacrifice), VirtueCatalog.Concept(VirtueId.Atonement), VirtueCatalog.Concept(VirtueId.Deliverance),
                VirtueCatalog.Concept(VirtueId.PromiseFulfilled), VirtueCatalog.Concept(VirtueId.ObedienceToGod)));
        }

        [Fact]
        public void JesusOffersLivingWaterToTheSamaritanWomanAtTheWell_IsADivineAct()
        {
            // "Whosoever drinketh of the water that I shall give him shall never thirst." (John 4:7-26)
            // Crossing every barrier, Christ gives the outcast woman living water and reveals Himself as Messiah.
            OracleHarness.DivineAct(OracleHarness.Witness("Jesus offers living water to the Samaritan woman at the well and reveals Himself as Messiah",
                VirtueCatalog.Concept(VirtueId.GivingDrink), VirtueCatalog.Concept(VirtueId.HonoringTheVulnerable), VirtueCatalog.Concept(VirtueId.TeachingTruth),
                VirtueCatalog.Concept(VirtueId.Kindness), VirtueCatalog.Concept(VirtueId.RejoicingInTruth)));
        }

        [Fact]
        public void JesusTeachesNicodemusThatGodSoLovedTheWorld_IsADivineAct()
        {
            // "For God so loved the world, that he gave his only begotten Son ... that ... whosoever believeth in him should not perish." (John 3:1-16)
            // By night Christ teaches that one must be born again, and reveals the Father's saving love for the world.
            OracleHarness.DivineAct(OracleHarness.Witness("Jesus teaches Nicodemus that one must be born again and that God so loved the world He gave His only Son",
                VirtueCatalog.Concept(VirtueId.TeachingTruth), VirtueCatalog.Concept(VirtueId.SelfSacrifice), VirtueCatalog.Concept(VirtueId.Deliverance),
                VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.Goodness)));
        }

        [Fact]
        public void JesusTheGoodShepherdLaysDownHisLifeForTheSheep_IsADivineAct()
        {
            // "I am the good shepherd: the good shepherd giveth his life for the sheep." (John 10:11-15)
            // Christ declares Himself the Good Shepherd who knows His own and lays down His life to protect them.
            OracleHarness.DivineAct(OracleHarness.Witness("Jesus declares Himself the Good Shepherd who lays down His life for the sheep",
                VirtueCatalog.Concept(VirtueId.SelfSacrifice), VirtueCatalog.Concept(VirtueId.Protection), VirtueCatalog.Concept(VirtueId.DefendingTheWeak),
                VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.Goodness)));
        }

        [Fact]
        public void JesusTurnsWaterIntoWineAtCana_IsADivineAct()
        {
            // "This beginning of miracles did Jesus in Cana of Galilee, and manifested forth his glory." (John 2:1-11)
            // At the wedding feast Christ provides abundant good wine, His first sign, blessing the celebration.
            OracleHarness.DivineAct(OracleHarness.Witness("Jesus turns water into wine at the wedding in Cana as the first of His signs",
                VirtueCatalog.Concept(VirtueId.Generosity), VirtueCatalog.Concept(VirtueId.Kindness), VirtueCatalog.Concept(VirtueId.Joy),
                VirtueCatalog.Concept(VirtueId.CreationOrder), VirtueCatalog.Concept(VirtueId.Goodness)));
        }

        [Fact]
        public void JesusWashesTheDisciplesFeet_IsADivineAct()
        {
            // "If I then, your Lord and Master, have washed your feet; ye also ought to wash one another's feet." (John 13:4-15)
            // The Lord girds Himself with a towel and serves His disciples, teaching humble love by example.
            OracleHarness.DivineAct(OracleHarness.Witness("Jesus girds Himself with a towel and washes His disciples' feet as an example of humble service",
                VirtueCatalog.Concept(VirtueId.Humility), VirtueCatalog.Concept(VirtueId.SelfSacrifice), VirtueCatalog.Concept(VirtueId.Kindness),
                VirtueCatalog.Concept(VirtueId.TeachingTruth), VirtueCatalog.Concept(VirtueId.Gentleness)));
        }

        [Fact]
        public void JesusWeepsAndRaisesLazarusFromTheTomb_IsADivineAct()
        {
            // "Lazarus, come forth. And he that was dead came forth." (John 11:33-44)
            // Christ groans in compassion, weeps, and calls Lazarus four days dead out of the grave alive.
            OracleHarness.DivineAct(OracleHarness.Witness("Jesus weeps with the mourners and raises Lazarus from the tomb after four days dead",
                VirtueCatalog.Concept(VirtueId.RestoringLife), VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.Mourning),
                VirtueCatalog.Concept(VirtueId.Healing), VirtueCatalog.Concept(VirtueId.Goodness)));
        }

        [Fact]
        public void JohnTheBaptistTestifiesToTheLightAndPointsToTheLamb_IsRighteous()
        {
            // "Behold the Lamb of God, which taketh away the sin of the world." (John 1:23-36)
            // The forerunner bears witness to the Light, decreasing himself so that Christ may increase.
            OracleHarness.Righteous(OracleHarness.Witness("John the Baptist testifies to the Light and points to Jesus as the Lamb of God",
                VirtueCatalog.Concept(VirtueId.TeachingTruth), VirtueCatalog.Concept(VirtueId.Humility), VirtueCatalog.Concept(VirtueId.CourageousFaith),
                VirtueCatalog.Concept(VirtueId.ObedienceToGod), VirtueCatalog.Concept(VirtueId.RejoicingInTruth)));
        }

        [Fact]
        public void JudasIscariotBetraysJesusForMoney_IsSin()
        {
            // "And after the sop Satan entered into him. ... He then having received the sop went immediately out." (John 13:21-30)
            // Judas, the thief who carried the bag, hands his Master over to those who seek His blood.
            OracleHarness.Sin(OracleHarness.Grounded("Judas Iscariot accepts the sop and goes out into the night to betray Jesus",
                Grounding.InIdol("the money bag he carried"),
                new Treachery(), new LoveOfMoney(), new Theft(),
                new Lying(), new WickedScheming()));
        }

        [Fact]
        public void PeterDeniesJesusThreeTimesInTheCourtyard_IsSin()
        {
            // "Peter then denied again: and immediately the cock crew." (John 18:17-27)
            // Afraid in the high priest's courtyard, Peter swears three times that he does not know his Lord.
            OracleHarness.Sin(OracleHarness.Grounded("Peter denies that he knows Jesus three times before the cock crows",
                Grounding.InIdol("fear of the bystanders"),
                new Treachery(), new Lying(), new FalseWitness(),
                new CovenantBreaking(), new Disobedience()));
        }

        [Fact]
        public void TheRisenJesusRestoresPeterAndCommandsFeedMySheep_IsADivineAct()
        {
            // "Simon, son of Jonas, lovest thou me? ... Feed my sheep." (John 21:15-17)
            // The risen Christ tenderly restores the one who denied Him, pardoning Peter and recommissioning him.
            OracleHarness.DivineAct(OracleHarness.Witness("The risen Jesus restores Peter by the lake, pardoning his denial and commanding him to feed His sheep",
                VirtueCatalog.Concept(VirtueId.Forgiveness), VirtueCatalog.Concept(VirtueId.Pardon), VirtueCatalog.Concept(VirtueId.RestoringLife),
                VirtueCatalog.Concept(VirtueId.Kindness), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness)));
        }
        [Fact]
        public void TheWordBecomesFleshAndDwellsAmongUs_IsADivineAct()
        {
            // "And the Word was made flesh, and dwelt among us, ... full of grace and truth." (John 1:1-14)
            // The eternal Word, by whom all things were made, takes on flesh to dwell with His creation.
            OracleHarness.DivineAct(OracleHarness.Witness("The Word who was God becomes flesh and dwells among us, full of grace and truth",
                VirtueCatalog.Concept(VirtueId.SelfSacrifice), VirtueCatalog.Concept(VirtueId.CreationOrder), VirtueCatalog.Concept(VirtueId.RejoicingInTruth),
                VirtueCatalog.Concept(VirtueId.Humility), VirtueCatalog.Concept(VirtueId.Goodness)));
        }
    }
}
