// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests
{
    public class FaithfulnessTests
    {
        [Fact]
        public void Faithfulness_IsNamed()
        {
            Faithfulness faith = new Faithfulness();

            Assert.Equal("Faithfulness", faith.Name);
        }

        [Fact]
        public void CovenantFaithfulness_ReadsFullyCoherent_ToOrder()
        {
            // "Great is your faithfulness." (Lamentations 3:23)
            Faithfulness faith = new Faithfulness();
            Act act = new Act("a covenant kept", VirtueCatalog.Concept(VirtueId.CovenantFaithfulness));

            Assert.Equal(1.0, faith.Read(act));
        }

        [Fact]
        public void Treachery_ReadsIncoherent_ToOrder()
        {
            // Breaking faith transgresses the order God decreed (Malachi 2:10; 1 Enoch 80).
            Faithfulness faith = new Faithfulness();
            Act act = new Act("a covenant betrayed", new Treachery());

            Assert.Equal(0.0, faith.Read(act));
        }
    }
}
