// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Luke narrative oracle: the engine must return the verdict Scripture gives at each step.
    public class LukeNarrativeTests
    {

        [Fact]
        public void ChristForgivesFromTheCross_IsADivineAct()
        {
            // "Father, forgive them, for they know not what they do." (Luke 23:34)
            // The crucified Christ pardons His executioners and offers Himself for sinners.
            OracleHarness.DivineAct(OracleHarness.Witness("Christ forgives His crucifiers from the cross",
                VirtueCatalog.Concept(VirtueId.Forgiveness), VirtueCatalog.Concept(VirtueId.Pardon), VirtueCatalog.Concept(VirtueId.SelfSacrifice), VirtueCatalog.Concept(VirtueId.Atonement), VirtueCatalog.Concept(VirtueId.Compassion)));
        }

        [Fact]
        public void ChristHealsTenLepersAndOneReturnsGivingThanks_IsADivineAct()
        {
            // "As they went they were cleansed ... one of them ... turned back, praising God." (Luke 17:12-19)
            // Christ cleanses the ten lepers by His healing word.
            OracleHarness.DivineAct(OracleHarness.Witness("Christ heals the ten lepers",
                VirtueCatalog.Concept(VirtueId.Healing), VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.HonoringTheVulnerable), VirtueCatalog.Concept(VirtueId.Goodness)));
        }

        [Fact]
        public void ChristPromisesParadiseToThePenitentThief_IsADivineAct()
        {
            // "Truly, I say to you, today you will be with me in Paradise." (Luke 23:43)
            // Christ pardons the dying thief who confesses Him.
            OracleHarness.DivineAct(OracleHarness.Witness("Christ promises Paradise to the penitent thief",
                VirtueCatalog.Concept(VirtueId.Pardon), VirtueCatalog.Concept(VirtueId.Forgiveness), VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.PromiseFulfilled), VirtueCatalog.Concept(VirtueId.Compassion)));
        }

        [Fact]
        public void FatherRunsToWelcomeHomeTheProdigalSon_IsRighteous()
        {
            // "While he was still a long way off, his father ... ran and embraced him." (Luke 15:20-24)
            // The father pardons the wayward son and rejoices over his return.
            OracleHarness.Righteous(OracleHarness.Witness("The father welcomes home the prodigal son",
                VirtueCatalog.Concept(VirtueId.Forgiveness), VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.Pardon), VirtueCatalog.Concept(VirtueId.Joy), VirtueCatalog.Concept(VirtueId.Generosity)));
        }
        [Fact]
        public void GabrielAnnouncesJohnsBirthToZechariah_IsADivineAct()
        {
            // "Your prayer has been heard, and your wife Elizabeth will bear you a son." (Luke 1:13-17)
            // God answers the barren couple and prepares a forerunner for the Lord.
            OracleHarness.DivineAct(OracleHarness.Witness("Gabriel announces the birth of John to Zechariah",
                VirtueCatalog.Concept(VirtueId.PromiseFulfilled), VirtueCatalog.Concept(VirtueId.RestoringLife), VirtueCatalog.Concept(VirtueId.Fidelity), VirtueCatalog.Concept(VirtueId.Goodness)));
        }

        [Fact]
        public void GoodSamaritanCaresForTheWoundedTraveler_IsRighteous()
        {
            // "He had compassion ... bound up his wounds ... took care of him." (Luke 10:33-35)
            // The neighbor who shows mercy across enmity, at his own cost.
            OracleHarness.Righteous(OracleHarness.Witness("The Good Samaritan binds the wounds of the beaten man",
                VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.Kindness), VirtueCatalog.Concept(VirtueId.CaringForTheSick),
                VirtueCatalog.Concept(VirtueId.Generosity), VirtueCatalog.Concept(VirtueId.SelfSacrifice), VirtueCatalog.Concept(VirtueId.HonoringTheVulnerable)));
        }

        [Fact]
        public void JudasBetraysJesusForMoney_IsSin()
        {
            // "Then Satan entered into Judas ... he ... conferred ... how he might betray him." (Luke 22:3-6)
            // Judas sells the innocent Christ to His enemies for silver.
            OracleHarness.Sin(OracleHarness.Witness("Judas agrees to betray Jesus for money",
                new Treachery(), new LoveOfMoney(), new Lying(), new CovenantBreaking()));
        }

        [Fact]
        public void MaryConsentsToTheAnnunciation_IsRighteous()
        {
            // "Behold, I am the servant of the Lord; let it be to me according to your word." (Luke 1:38)
            // Mary's humble, trusting, obedient submission to God's call.
            OracleHarness.Righteous(OracleHarness.Witness("Mary submits to the angel's word at the Annunciation",
                VirtueCatalog.Concept(VirtueId.Humility), VirtueCatalog.Concept(VirtueId.ObedienceToGod), VirtueCatalog.Concept(VirtueId.Trust), VirtueCatalog.Concept(VirtueId.CourageousFaith), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void MaryMagnifiesTheLordInTheMagnificat_IsRighteous()
        {
            // "My soul magnifies the Lord ... he has regarded the low estate of his servant." (Luke 1:46-55)
            // Mary worships God who lifts the lowly and fills the hungry.
            OracleHarness.Righteous(OracleHarness.Witness("Mary sings the Magnificat in praise of God",
                VirtueCatalog.Concept(VirtueId.Worship), VirtueCatalog.Concept(VirtueId.Joy), VirtueCatalog.Concept(VirtueId.Humility), VirtueCatalog.Concept(VirtueId.RejoicingInTruth), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void PeterDeniesChristThreeTimes_IsSin()
        {
            // "Man, I do not know what you are talking about ... and the cock crowed." (Luke 22:57-61)
            // Peter denies his Lord out of fear, then weeps bitterly.
            OracleHarness.Sin(OracleHarness.Witness("Peter denies Jesus three times in the courtyard",
                new Lying(), new FalseWitness(), new CovenantBreaking()));
        }

        [Fact]
        public void PriestAndLevitePassByTheBeatenMan_IsSin()
        {
            // "A priest ... saw him ... passed by on the other side. So likewise a Levite." (Luke 10:31-32)
            // Religious men withhold mercy from a dying neighbor.
            OracleHarness.Sin(OracleHarness.Witness("The priest and Levite pass by the dying man",
                new Indifference(), new Heartlessness(), new WithholdingWhatIsDue()));
        }

        [Fact]
        public void ProdigalSonSquandersAndRepents_IsRighteous()
        {
            // "I will arise and go to my father, and I will say ... I have sinned." (Luke 15:18-21)
            // Coming to himself, the son turns back in humble repentance.
            OracleHarness.Righteous(OracleHarness.Witness("The prodigal son returns in repentance",
                VirtueCatalog.Concept(VirtueId.Repentance), VirtueCatalog.Concept(VirtueId.Humility), VirtueCatalog.Concept(VirtueId.PovertyOfSpirit)));
        }

        [Fact]
        public void TheIncarnationOfChrist_IsADivineAct()
        {
            // "The Holy Spirit will come upon you ... the child to be born will be called holy." (Luke 1:35; 2:7)
            // God takes flesh to dwell with and save His people.
            OracleHarness.DivineAct(OracleHarness.Witness("The Son of God is conceived and born of Mary",
                VirtueCatalog.Concept(VirtueId.SelfSacrifice), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.PromiseFulfilled),
                VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.Goodness), VirtueCatalog.Concept(VirtueId.Purity)));
        }

        [Fact]
        public void TheResurrectionOfChrist_IsADivineAct()
        {
            // "He is not here, but has risen." (Luke 24:5-6)
            // God raises the crucified Christ, conquering death for His people.
            OracleHarness.DivineAct(OracleHarness.Witness("Christ is raised from the dead",
                VirtueCatalog.Concept(VirtueId.RestoringLife), VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.PromiseFulfilled),
                VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.Goodness)));
        }

        [Fact]
        public void ZacchaeusRepentsAndRestoresFourfold_IsRighteous()
        {
            // "Half of my goods I give to the poor ... I restore it fourfold." (Luke 19:8-9)
            // The chief tax collector repents, gives generously, and makes just restitution.
            OracleHarness.Righteous(OracleHarness.Witness("Zacchaeus repents and restores what he took",
                VirtueCatalog.Concept(VirtueId.Repentance), VirtueCatalog.Concept(VirtueId.Generosity), VirtueCatalog.Concept(VirtueId.JustRecompense), VirtueCatalog.Concept(VirtueId.Righteousness)));
        }
    }
}
