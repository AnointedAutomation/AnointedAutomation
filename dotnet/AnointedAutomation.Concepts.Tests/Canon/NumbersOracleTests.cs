// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Oracle 04: Numbers.
    public class NumbersOracleTests
    {
        [Fact]
        public void KorahsRebellion_IsSin()
        {
            // Korah and his company rise against the LORD's appointed order (Numbers 16).
            OracleHarness.Sin(OracleHarness.Witness("Korah's rebellion", new Defiance(), new SelfExaltation()));
        }

        [Fact]
        public void TheBronzeSerpentHealing_IsADivineAct()
        {
            // God provides healing for those who look in faith (Numbers 21:8-9; cf. John 3:14).
            OracleHarness.DivineAct(OracleHarness.Witness("the bronze serpent", VirtueCatalog.Concept(VirtueId.Healing), VirtueCatalog.Concept(VirtueId.Compassion)));
        }

        [Fact]
        public void TheDaughtersOfZelophehad_InheritInJustice()
        {
            // No sons remained, so the inheritance passes to the daughters: a startling justice for
            // women in antiquity (Numbers 27:1-11).
            OracleHarness.Righteous(OracleHarness.Witness("the daughters of Zelophehad inherit",
                VirtueCatalog.Concept(VirtueId.JustRecompense), VirtueCatalog.Concept(VirtueId.HonoringTheVulnerable)));
        }

        [Fact]
        public void TheWildernessGrumbling_IsSin()
        {
            // Refusing to trust God at the border of the land (Numbers 14).
            OracleHarness.Sin(OracleHarness.Witness("the wilderness rebellion", new Disobedience(), new Defiance()));
        }
    }
}
