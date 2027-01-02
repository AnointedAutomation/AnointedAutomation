// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Oracle 11 & 12: 1 and 2 Chronicles.
    public class ChroniclesOracleTests
    {

        [Fact]
        public void ApostasyUnderWickedKings_IsSin()
        {
            // Manasseh and others lead Judah into idolatry and bloodshed (2 Chronicles 33).
            OracleHarness.Sin(OracleHarness.Witness("Judah's apostasy", new FalseWorship(), new Defiance()));
        }
        [Fact]
        public void DavidOrdersWholeheartedWorship_IsRighteous()
        {
            // David sets the worship of the LORD in order and gives wholeheartedly (1 Chronicles 16; 29).
            OracleHarness.Righteous(OracleHarness.Witness("David orders the worship", VirtueCatalog.Concept(VirtueId.Worship), VirtueCatalog.Concept(VirtueId.ObedienceToGod)));
        }

        [Fact]
        public void DavidsPridefulCensus_IsSin()
        {
            // Numbering the fighting men in pride, trusting strength over God (1 Chronicles 21).
            OracleHarness.Sin(OracleHarness.Witness("David's prideful census", new SelfExaltation()));
        }

        [Fact]
        public void IfMyPeopleHumbleThemselves_IsRighteous()
        {
            // "If my people ... will humble themselves and pray ... I will forgive." (2 Chronicles 7:14)
            OracleHarness.Righteous(OracleHarness.Witness("the people humble themselves", VirtueCatalog.Concept(VirtueId.Repentance), VirtueCatalog.Concept(VirtueId.Humility)));
        }
    }
}
