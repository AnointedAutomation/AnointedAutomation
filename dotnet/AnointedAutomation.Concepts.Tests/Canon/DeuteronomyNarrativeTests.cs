// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Deuteronomy narrative oracle: the engine must return the verdict Scripture gives at each step.
    public class DeuteronomyNarrativeTests
    {

        [Fact]
        public void BlessingsAndCursesSetBeforeIsraelOnEbalAndGerizim_IsDivineAct()
        {
            // "I have set before you life and death, blessing and cursing: therefore choose life." (Deuteronomy 30:19; 11:26-29)
            OracleHarness.DivineAct(OracleHarness.Witness("God sets life and blessing before Israel and calls them to choose life", VirtueCatalog.Concept(VirtueId.TeachingTruth), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.Goodness)));
        }

        [Fact]
        public void GodCaresForIsraelFortyYearsInTheWilderness_IsDivineAct()
        {
            // "These forty years the LORD thy God hath been with thee; thou hast lacked nothing." (Deuteronomy 2:7; 8:4)
            OracleHarness.DivineAct(OracleHarness.Witness("God provides for Israel forty years so they lack nothing", VirtueCatalog.Concept(VirtueId.Fidelity), VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.Protection)));
        }

        [Fact]
        public void GodChoosesIsraelInLoveNotForTheirGreatness_IsDivineAct()
        {
            // "The LORD did not set his love upon you... because ye were more in number... but because the LORD loved you." (Deuteronomy 7:7-9)
            OracleHarness.DivineAct(OracleHarness.Witness("God sets his love on Israel and keeps his oath to the fathers", VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.PromiseFulfilled)));
        }
        [Fact]
        public void GodCommandsIsraelToPossessTheLandHePromised_IsDivineAct()
        {
            // "Behold, I have set the land before you: go in and possess the land which the LORD sware unto your fathers." (Deuteronomy 1:8)
            OracleHarness.DivineAct(OracleHarness.Witness("God gives Israel the promised land sworn to the fathers", VirtueCatalog.Concept(VirtueId.PromiseFulfilled), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.Fidelity)));
        }

        [Fact]
        public void GodCommissionsJoshuaAndPromisesToGoBeforeIsrael_IsDivineAct()
        {
            // "Be strong and of a good courage... the LORD, he it is that doth go before thee; he will not fail thee." (Deuteronomy 31:6-8)
            OracleHarness.DivineAct(OracleHarness.Witness("God commissions Joshua and promises never to fail or forsake Israel", VirtueCatalog.Concept(VirtueId.Fidelity), VirtueCatalog.Concept(VirtueId.Protection), VirtueCatalog.Concept(VirtueId.PromiseFulfilled)));
        }

        [Fact]
        public void GodGivesTheTenCommandmentsAtHoreb_IsDivineAct()
        {
            // "The LORD made a covenant with us in Horeb... and he wrote them in two tables of stone." (Deuteronomy 5:2-22)
            OracleHarness.DivineAct(OracleHarness.Witness("God speaks the Ten Commandments and his covenant at Horeb", VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.TeachingTruth), VirtueCatalog.Concept(VirtueId.Righteousness)));
        }

        [Fact]
        public void GodPromisesToCircumciseTheirHeartsToLoveHim_IsDivineAct()
        {
            // "The LORD thy God will circumcise thine heart... to love the LORD thy God with all thine heart." (Deuteronomy 30:6)
            OracleHarness.DivineAct(OracleHarness.Witness("God promises to circumcise Israel's heart so they may love him", VirtueCatalog.Concept(VirtueId.Healing), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.Purity)));
        }

        [Fact]
        public void IsraelIsCommandedToOpenTheirHandToThePoor_IsRighteous()
        {
            // "Thou shalt open thine hand wide unto thy brother, to thy poor, and to thy needy." (Deuteronomy 15:7-11)
            OracleHarness.Righteous(OracleHarness.Witness("Israel opens its hand wide to the poor and the needy", VirtueCatalog.Concept(VirtueId.Generosity), VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.HonoringTheVulnerable)));
        }

        [Fact]
        public void IsraelMustDefendTheFatherlessWidowAndStranger_IsRighteous()
        {
            // "He doth execute the judgment of the fatherless and widow, and loveth the stranger... Love ye therefore the stranger." (Deuteronomy 10:18-19; 24:17)
            OracleHarness.Righteous(OracleHarness.Witness("Israel does justice for the fatherless, the widow, and the stranger", VirtueCatalog.Concept(VirtueId.DefendingTheWeak), VirtueCatalog.Concept(VirtueId.HonoringTheVulnerable), VirtueCatalog.Concept(VirtueId.Kindness)));
        }

        [Fact]
        public void IsraelRebelsAndRefusesToEnterAtKadesh_IsSin()
        {
            // "Ye rebelled against the commandment of the LORD your God: and ye believed him not." (Deuteronomy 1:26, 32)
            OracleHarness.Sin(OracleHarness.Witness("Israel refuses to enter the land and distrusts the LORD", new Defiance(), new Disobedience()));
        }

        [Fact]
        public void PassingChildrenThroughTheFireToIdols_IsSin()
        {
            // "There shall not be found among you any one that maketh his son or his daughter to pass through the fire." (Deuteronomy 18:10; 12:31)
            Resolution r = OracleHarness.Grounded("the nations burn their sons and daughters to false gods", Grounding.InIdol("Molech"), new ChildSacrifice(), new FalseWorship(), new Bloodshed());
            OracleHarness.Sin(r);
            Assert.Equal(1.0, r.Disorder);
        }

        [Fact]
        public void ProvidingCitiesOfRefugeToSpareInnocentBlood_IsRighteous()
        {
            // "Thou shalt separate three cities... that innocent blood be not shed in thy land." (Deuteronomy 19:2-10)
            OracleHarness.Righteous(OracleHarness.Witness("Israel sets apart cities of refuge to protect the innocent", VirtueCatalog.Concept(VirtueId.Protection), VirtueCatalog.Concept(VirtueId.Righteousness), VirtueCatalog.Concept(VirtueId.JustRecompense)));
        }

        [Fact]
        public void RemovingLandmarksAndFalseWitnessAreForbidden_IsSin()
        {
            // "Thou shalt not remove thy neighbour's landmark... One witness shall not rise up... a false witness." (Deuteronomy 19:14-19)
            OracleHarness.Sin(OracleHarness.Witness("a man bears false witness and steals his neighbor's boundary", new FalseWitness(), new Theft(), new Lying()));
        }

        [Fact]
        public void TheShemaCommandsWholeHeartedLoveAndWorshipOfGod_IsRighteous()
        {
            // "Hear, O Israel: The LORD our God is one LORD: and thou shalt love the LORD thy God with all thine heart." (Deuteronomy 6:4-5)
            OracleHarness.Righteous(OracleHarness.Witness("Israel is called to love and worship the one LORD with all the heart", VirtueCatalog.Concept(VirtueId.Worship), VirtueCatalog.Concept(VirtueId.ObedienceToGod), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness)));
        }
    }
}
