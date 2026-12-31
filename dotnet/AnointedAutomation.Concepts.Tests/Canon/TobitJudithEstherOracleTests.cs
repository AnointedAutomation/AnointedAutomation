// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Oracle 17, 18, 19: Tobit, Judith, Esther.
    public class TobitJudithEstherOracleTests
    {

        [Fact]
        public void EstherDeliversHerPeopleFromGenocide_IsRighteous()
        {
            // "If I perish, I perish." (Esther 4:16) Courage to save her people.
            OracleHarness.Righteous(OracleHarness.Witness("Esther pleads for her people",
                VirtueCatalog.Concept(VirtueId.CourageousFaith), VirtueCatalog.Concept(VirtueId.Protection)));
        }

        [Fact]
        public void GodDeliversThroughJudith_DefendsTheWeak()
        {
            // God saves His people from the besieging oppressor through Judith's faith (Judith 8-13).
            OracleHarness.DivineAct(OracleHarness.Witness("the deliverance through Judith",
                VirtueCatalog.Concept(VirtueId.Deliverance), VirtueCatalog.Concept(VirtueId.DefendingTheWeak)));
        }

        [Fact]
        public void GodsProvidentialHealing_IsADivineAct()
        {
            // God sends Raphael to heal Tobit and deliver Sarah (Tobit 3:16-17; 11).
            OracleHarness.DivineAct(OracleHarness.Witness("God heals Tobit", VirtueCatalog.Concept(VirtueId.Healing), VirtueCatalog.Concept(VirtueId.Compassion)));
        }

        [Fact]
        public void HamansGenocidalPlot_IsGraveSin()
        {
            // Haman plots to destroy all the Jews out of wounded pride (Esther 3).
            Resolution r = OracleHarness.Witness("Haman's plot to destroy a people", new Murder(), new SelfExaltation());

            OracleHarness.Sin(r);
            Assert.Equal(1.0, r.Disorder);
        }
        [Fact]
        public void TobitsAlmsgivingAndBurialOfTheDead_IsRighteous()
        {
            // Tobit risks himself to feed the hungry and bury the dead (Tobit 1:16-17; 4:7-11).
            OracleHarness.Righteous(OracleHarness.Witness("Tobit's almsgiving", VirtueCatalog.Concept(VirtueId.Generosity), VirtueCatalog.Concept(VirtueId.Compassion)));
        }
    }
}
