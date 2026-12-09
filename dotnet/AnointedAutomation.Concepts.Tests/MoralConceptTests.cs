// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests
{
    public class MoralConceptTests
    {
        [Fact]
        public void MoralConcept_IsAbstract()
        {
            // A moral concept is abstract code, not a magic string; each concrete concept supplies
            // its own name, Scripture, and stance toward God's character.
            Assert.True(typeof(MoralConcept).IsAbstract);
        }

        [Fact]
        public void Compassion_UpholdsLoveAndMercy_AndCarriesScripture()
        {
            // "Be merciful, even as your Father is merciful." (Luke 6:36)
            MoralConcept compassion = VirtueCatalog.Concept(VirtueId.Compassion);

            Assert.True(compassion.Upholds(new LoveFacet()));
            Assert.True(compassion.Upholds(new Mercy()));
            Assert.False(compassion.Violates(new Justice()));
            Assert.False(string.IsNullOrEmpty(compassion.Scripture));
        }

        [Fact]
        public void Murder_ViolatesJusticeAndLove()
        {
            // "You shall not murder." (Exodus 20:13)
            Murder murder = new Murder();

            Assert.True(murder.Violates(new Justice()));
            Assert.True(murder.Violates(new LoveFacet()));
            Assert.False(murder.Upholds(new Mercy()));
        }

        [Fact]
        public void Act_CarriesItsConcepts_AndADescription()
        {
            MoralConcept compassion = VirtueCatalog.Concept(VirtueId.Compassion);
            Act act = new Act("the Samaritan binds the wounds", compassion);

            Assert.Equal("the Samaritan binds the wounds", act.Description);
            Assert.Single(act.Concepts);
            Assert.Same(compassion, act.Concepts[0]);
        }
    }
}
