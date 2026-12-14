// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Oracle 73: Revelation.
    public class RevelationOracleTests
    {
        [Fact]
        public void TheLambWhoWasSlain_IsADivineAct()
        {
            // "Worthy is the Lamb, who was slain." (Revelation 5:12)
            OracleHarness.DivineAct(OracleHarness.Witness("the Lamb who was slain", VirtueCatalog.Concept(VirtueId.SelfSacrifice), VirtueCatalog.Concept(VirtueId.Atonement)));
        }

        [Fact]
        public void TrueAndJustAreHisJudgments_IsADivineAct()
        {
            // "True and just are his judgments." (Revelation 19:2)
            OracleHarness.DivineAct(OracleHarness.Witness("true and just judgments", VirtueCatalog.Concept(VirtueId.Righteousness), VirtueCatalog.Concept(VirtueId.JustRecompense)));
        }

        [Fact]
        public void EveryDeadJudgedFromTheBooks_IsADivineAct()
        {
            // "The dead were judged ... according to what they had done as recorded in the books."
            // (Revelation 20:12) The heavenly record, the engine's HeavenlyTablets.
            OracleHarness.DivineAct(OracleHarness.Witness("judged from the books", VirtueCatalog.Concept(VirtueId.JustRecompense)));
        }

        [Fact]
        public void TheNewCreation_OrderRestored_IsADivineAct()
        {
            // "I am making everything new ... no more death or mourning." (Revelation 21:4-5)
            OracleHarness.DivineAct(OracleHarness.Witness("the new creation", VirtueCatalog.Concept(VirtueId.CreationOrder), VirtueCatalog.Concept(VirtueId.RestoringLife)));
        }
    }
}
