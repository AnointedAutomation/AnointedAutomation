// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Oracle 15 & 16: Ezra & Nehemiah, and 2 Ezra / Ezra Sutuel.
    public class EzraNehemiahOracleTests
    {
        [Fact]
        public void GodBringsBackTheExiles_IsFaithfulDeliverance()
        {
            // The LORD moves Cyrus and restores His people to rebuild (Ezra 1).
            OracleHarness.DivineAct(OracleHarness.Witness("the return from exile",
                VirtueCatalog.Concept(VirtueId.CovenantFaithfulness), VirtueCatalog.Concept(VirtueId.Deliverance)));
        }

        [Fact]
        public void TheCovenantRenewalAndConfession_IsRighteous()
        {
            // The people confess and rededicate themselves to the LORD (Nehemiah 9).
            OracleHarness.Righteous(OracleHarness.Witness("the covenant renewed", VirtueCatalog.Concept(VirtueId.Repentance), VirtueCatalog.Concept(VirtueId.Worship)));
        }

        [Fact]
        public void NehemiahEndsTheOppressionOfThePoor_IsRighteous()
        {
            // He rebukes the nobles for exacting usury and restores what was taken (Nehemiah 5).
            OracleHarness.Righteous(OracleHarness.Witness("Nehemiah relieves the poor",
                VirtueCatalog.Concept(VirtueId.JustRecompense), VirtueCatalog.Concept(VirtueId.Generosity)));
        }

        [Fact]
        public void GodsJudgmentIsBothJustAndMerciful_IsADivineAct()
        {
            // The apocalyptic Ezra wrestles with, and rests in, God's justice joined to His mercy
            // (2 Ezra / 4 Ezra).
            OracleHarness.DivineAct(OracleHarness.Witness("God's righteous, merciful judgment",
                VirtueCatalog.Concept(VirtueId.Righteousness), VirtueCatalog.Concept(VirtueId.Pardon)));
        }
    }
}
