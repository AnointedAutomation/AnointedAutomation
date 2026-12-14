// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests
{
    public class JusticeTests
    {
        [Fact]
        public void Justice_IsNamed()
        {
            Justice justice = new Justice();

            Assert.Equal("Justice", justice.Name);
        }

        [Fact]
        public void JustAct_RendersWhatIsDue_ReadsFullyCoherent()
        {
            // "Render to all what is due them." (Romans 13:7)
            Justice justice = new Justice();
            Act act = new Act("a debt rendered", VirtueCatalog.Concept(VirtueId.JustRecompense));

            Assert.Equal(1.0, justice.Read(act));
        }

        [Fact]
        public void Theft_ReadsIncoherent_ToJustice()
        {
            // Taking what is not yours wrongs the neighbour (Exodus 20:15).
            Justice justice = new Justice();
            Act act = new Act("a theft", new Theft());

            Assert.Equal(0.0, justice.Read(act));
        }

        [Fact]
        public void IndifferentAct_ReadsNeutral_ToJustice()
        {
            // An act that neither renders due nor wrongs anyone sits at the neutral midpoint.
            Justice justice = new Justice();
            Act act = new Act("watching a sunset");

            Assert.Equal(0.5, justice.Read(act));
        }
    }
}
