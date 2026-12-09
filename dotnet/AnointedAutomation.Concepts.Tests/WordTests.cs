// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests
{
    public class WordTests
    {
        [Fact]
        public void Speaking_CarriesADeedIntoReality_AndReturnsItsResolution()
        {
            // "Through him all things were made." (John 1:3) The Word is the medium through which an
            // agent and reality meet, not a locked gate.
            Reality reality = Reality.Revealed();
            Word word = new Word(reality);

            Resolution resolution = word.Speak(new Act("a mercy", VirtueCatalog.Concept(VirtueId.Compassion)), Grounding.InGod());

            Assert.Equal(1.0, resolution.Reading("Mercy"));
        }

        [Fact]
        public void Speaking_RecordsTheDeedOnReality()
        {
            // The medium does not bypass reality; what is spoken through it is written on the tablets.
            Reality reality = Reality.Revealed();
            Word word = new Word(reality);

            word.Speak(new Act("a kindness", VirtueCatalog.Concept(VirtueId.JustRecompense)), Grounding.InGod());

            Assert.Single(reality.Tablets.History());
        }
    }
}
