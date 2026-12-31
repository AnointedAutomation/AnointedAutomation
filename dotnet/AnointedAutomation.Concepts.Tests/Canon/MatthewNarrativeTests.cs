// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Matthew narrative oracle: the engine must return the verdict Scripture gives at each step.
    public class MatthewNarrativeTests
    {

        [Fact]
        public void ChristDescribesTheLastJudgmentOfTheNations_IsADivineAct()
        {
            // "I was an hungred, and ye gave me meat ... thirsty ... a stranger ... naked ... sick ... in prison." (Matthew 25:31-40)
            // The King names the works of mercy by which the sheep are known.
            OracleHarness.DivineAct(OracleHarness.Witness("Christ names the works of mercy at the judgment (Matthew 25:31-40)",
                VirtueCatalog.Concept(VirtueId.TeachingTruth), VirtueCatalog.Concept(VirtueId.FeedingTheHungry), VirtueCatalog.Concept(VirtueId.GivingDrink), VirtueCatalog.Concept(VirtueId.Hospitality),
                VirtueCatalog.Concept(VirtueId.ClothingTheNaked), VirtueCatalog.Concept(VirtueId.CaringForTheSick), VirtueCatalog.Concept(VirtueId.VisitingThePrisoner)));
        }

        [Fact]
        public void ChristFeedsTheFiveThousand_IsADivineAct()
        {
            // Moved with compassion, Christ multiplies the loaves and "they did all eat, and were filled." (Matthew 14:14-21)
            // Divine compassion that feeds the hungry multitude.
            OracleHarness.DivineAct(OracleHarness.Witness("Christ feeds the five thousand (Matthew 14:14-21)",
                VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.FeedingTheHungry), VirtueCatalog.Concept(VirtueId.Generosity), VirtueCatalog.Concept(VirtueId.Goodness), VirtueCatalog.Concept(VirtueId.CreationOrder)));
        }

        [Fact]
        public void ChristGivesHimselfInTheCovenantOfHisBlood_IsADivineAct()
        {
            // "This is my blood of the new testament, which is shed for many for the remission of sins." (Matthew 26:26-28)
            // Christ offers Himself as the atoning sacrifice of the new covenant.
            OracleHarness.DivineAct(OracleHarness.Witness("Christ institutes the covenant in His blood (Matthew 26:26-28)",
                VirtueCatalog.Concept(VirtueId.SelfSacrifice), VirtueCatalog.Concept(VirtueId.Atonement), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.Pardon), VirtueCatalog.Concept(VirtueId.Deliverance)));
        }

        [Fact]
        public void ChristHealsTheLeperAndTheSick_IsADivineAct()
        {
            // Christ cleanses the leper, heals the centurion's servant and Peter's mother-in-law, and "healed all that were sick." (Matthew 8:1-17)
            // Divine compassion that restores the broken body.
            OracleHarness.DivineAct(OracleHarness.Witness("Christ heals the leper and the sick (Matthew 8:1-17)",
                VirtueCatalog.Concept(VirtueId.Healing), VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.CaringForTheSick), VirtueCatalog.Concept(VirtueId.Goodness), VirtueCatalog.Concept(VirtueId.Deliverance)));
        }

        [Fact]
        public void ChristIsRaisedAndSendsTheGreatCommission_IsADivineAct()
        {
            // "He is not here: for he is risen ... Go ye therefore, and teach all nations." (Matthew 28:6,19-20)
            // God raises Christ from the dead and the risen Lord commissions His church.
            OracleHarness.DivineAct(OracleHarness.Witness("The risen Christ gives the Great Commission (Matthew 28:6,19-20)",
                VirtueCatalog.Concept(VirtueId.RestoringLife), VirtueCatalog.Concept(VirtueId.PromiseFulfilled), VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.TeachingTruth), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness)));
        }

        [Fact]
        public void ChristPreachesTheBeatitudes_IsADivineAct()
        {
            // "Blessed are the poor in spirit ... they that mourn ... the meek ... they which hunger ... for righteousness." (Matthew 5:3-10)
            // Christ teaches the very shape of kingdom blessedness.
            OracleHarness.DivineAct(OracleHarness.Witness("Christ teaches the Beatitudes on the mount (Matthew 5:3-10)",
                VirtueCatalog.Concept(VirtueId.TeachingTruth), VirtueCatalog.Concept(VirtueId.PovertyOfSpirit), VirtueCatalog.Concept(VirtueId.Mourning), VirtueCatalog.Concept(VirtueId.Meekness),
                VirtueCatalog.Concept(VirtueId.HungerForRighteousness), VirtueCatalog.Concept(VirtueId.Purity), VirtueCatalog.Concept(VirtueId.Peacemaking)));
        }

        [Fact]
        public void ChristResistsTheTempterInTheWilderness_IsADivineAct()
        {
            // Christ answers Satan with "It is written," refusing bread, presumption, and idolatrous power. (Matthew 4:1-11)
            // Perfect obedience, self-control, and worship of God alone.
            OracleHarness.DivineAct(OracleHarness.Witness("Christ overcomes the temptations in the wilderness (Matthew 4:1-11)",
                VirtueCatalog.Concept(VirtueId.ObedienceToGod), VirtueCatalog.Concept(VirtueId.SelfControl), VirtueCatalog.Concept(VirtueId.Worship), VirtueCatalog.Concept(VirtueId.Endurance), VirtueCatalog.Concept(VirtueId.CourageousFaith)));
        }

        [Fact]
        public void ChristStillsTheStormOverChaos_IsADivineAct()
        {
            // "He arose, and rebuked the winds and the sea; and there was a great calm." (Matthew 8:23-27)
            // The Lord of creation orders the raging waters and delivers His disciples.
            OracleHarness.DivineAct(OracleHarness.Witness("Christ stills the storm on the sea (Matthew 8:23-27)",
                VirtueCatalog.Concept(VirtueId.CreationOrder), VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.Protection), VirtueCatalog.Concept(VirtueId.Peace)));
        }

        [Fact]
        public void ChristTeachesLoveOfEnemiesAndForgiveness_IsADivineAct()
        {
            // "Love your enemies ... if ye forgive men their trespasses, your heavenly Father will also forgive you." (Matthew 5:44; 6:14)
            // The Lord commands enemy-love, mercy, and the forgiveness of debts.
            OracleHarness.DivineAct(OracleHarness.Witness("Christ teaches love of enemies and forgiveness (Matthew 5:44; 6:14)",
                VirtueCatalog.Concept(VirtueId.TeachingTruth), VirtueCatalog.Concept(VirtueId.Forgiveness), VirtueCatalog.Concept(VirtueId.Kindness), VirtueCatalog.Concept(VirtueId.Peacemaking), VirtueCatalog.Concept(VirtueId.Compassion)));
        }

        [Fact]
        public void ChristTeachesUnlimitedForgivenessSeventyTimesSeven_IsADivineAct()
        {
            // "I say not unto thee, Until seven times: but, Until seventy times seven." (Matthew 18:21-35)
            // The parable of the unforgiving servant commands boundless mercy and pardon.
            OracleHarness.DivineAct(OracleHarness.Witness("Christ teaches forgiveness seventy times seven (Matthew 18:21-35)",
                VirtueCatalog.Concept(VirtueId.TeachingTruth), VirtueCatalog.Concept(VirtueId.Forgiveness), VirtueCatalog.Concept(VirtueId.Pardon), VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.Mourning)));
        }
        [Fact]
        public void GodIsWithUsInTheBirthOfChrist_IsADivineAct()
        {
            // "Behold, the virgin shall conceive ... and they shall call his name Immanuel, God with us." (Matthew 1:18-23)
            // The Holy Spirit conceives Christ; the promise to the house of David is fulfilled.
            OracleHarness.DivineAct(OracleHarness.Witness("The Holy Spirit conceives Christ in the virgin (Matthew 1:18-23)",
                VirtueCatalog.Concept(VirtueId.CreationOrder), VirtueCatalog.Concept(VirtueId.PromiseFulfilled), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.Goodness)));
        }

        [Fact]
        public void HerodSlaughtersTheInnocentsOfBethlehem_IsSin()
        {
            // "Herod ... slew all the children that were in Bethlehem ... from two years old and under." (Matthew 2:16)
            // Murderous bloodshed of infants out of jealous rage. Capital vice: disorder is total.
            Resolution r = OracleHarness.Witness("Herod massacres the infants of Bethlehem (Matthew 2:16)",
                new Murder(), new Bloodshed(), new Jealousy(), new FitsOfRage(), new Oppression());
            OracleHarness.Sin(r);
            Assert.Equal(1.0, r.Disorder);
        }

        [Fact]
        public void JohnBaptizesCallingForRepentance_IsRighteous()
        {
            // "Repent ye: for the kingdom of heaven is at hand." (Matthew 3:1-6)
            // John preaches truth and a baptism of repentance, preparing the way of the Lord.
            OracleHarness.Righteous(OracleHarness.Witness("John the Baptist preaches repentance in the wilderness (Matthew 3:1-6)",
                VirtueCatalog.Concept(VirtueId.TeachingTruth), VirtueCatalog.Concept(VirtueId.Repentance), VirtueCatalog.Concept(VirtueId.Righteousness), VirtueCatalog.Concept(VirtueId.ObedienceToGod)));
        }

        [Fact]
        public void JosephTakesMaryAsWifeInObedience_IsRighteous()
        {
            // Joseph, a just man, obeys the angel and takes Mary, sparing her shame. (Matthew 1:19-24)
            // Quiet obedience to God and protective compassion for the vulnerable.
            OracleHarness.Righteous(OracleHarness.Witness("Joseph obeys the angel and takes Mary as his wife (Matthew 1:24)",
                VirtueCatalog.Concept(VirtueId.ObedienceToGod), VirtueCatalog.Concept(VirtueId.Righteousness), VirtueCatalog.Concept(VirtueId.Protection), VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.Trust)));
        }

        [Fact]
        public void JudasBetraysChristForThirtyPieces_IsSin()
        {
            // "What will ye give me, and I will deliver him unto you? And they covenanted with him for thirty pieces of silver." (Matthew 26:14-16)
            // Treacherous betrayal of the innocent for greed.
            OracleHarness.Sin(OracleHarness.Witness("Judas betrays Christ for thirty pieces of silver (Matthew 26:14-16)",
                new Treachery(), new LoveOfMoney(), new Lying(), new CovenantBreaking()));
        }

        [Fact]
        public void PilateCondemnsTheInnocentToBeCrucified_IsSin()
        {
            // Pilate, finding no fault, washes his hands yet delivers the innocent Christ to be crucified. (Matthew 27:24-26)
            // Bloodshed of the innocent through cowardly injustice and false condemnation.
            Resolution r = OracleHarness.Witness("Pilate condemns the innocent Christ to crucifixion (Matthew 27:24-26)",
                new Bloodshed(), new Condemnation(), new Wrongdoing(), new Oppression(), new FalseWitness());
            OracleHarness.Sin(r);
            Assert.Equal(1.0, r.Disorder);
        }
    }
}
