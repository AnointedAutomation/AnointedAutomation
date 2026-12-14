// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    /// <summary>
    /// Gap 9: the two axes of a verdict are independent and can diverge. A deed can carry much good
    /// and still unleash total destruction. These tests pin that behavior so it is a documented,
    /// intended property and not a surprise: coherence measures distance from God's character;
    /// disorder measures the destruction the gravest wrong unleashes; one good does not cancel the
    /// other.
    /// </summary>
    public class DivergenceTests
    {
        [Fact]
        public void MuchGoodWithOneCapitalSin_ReadsHalfCoherentButFullyDisordering()
        {
            // Compassion, generosity, and worship, alongside a murder. The good lifts coherence past
            // the midpoint, yet the murder unleashes total disorder. "Whoever keeps the whole law and
            // yet stumbles at just one point is guilty of breaking all of it." (James 2:10)
            Resolution r = OracleHarness.Witness("a benefactor who is also a murderer",
                VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.Generosity), VirtueCatalog.Concept(VirtueId.Worship), new Murder());

            OracleHarness.Exact(r, 0.625, 1.0);
            Assert.True(r.Coherence > 0.5);   // it does not look like simple sin ...
            Assert.Equal(1.0, r.Disorder);    // ... yet it destabilizes reality utterly.
        }

        [Fact]
        public void TheTwoAxesAreIndependent_DisorderTracksTheWorstWrong_NotTheAverage()
        {
            // Adding more good raises coherence but does not lower disorder: the gravest wrong still
            // governs the destruction unleashed.
            Resolution oneVirtue = OracleHarness.Witness("a kindness beside a theft", VirtueCatalog.Concept(VirtueId.Kindness), new Theft());
            Resolution manyVirtues = OracleHarness.Witness("many kindnesses beside the same theft",
                VirtueCatalog.Concept(VirtueId.Kindness), VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.Generosity), new Theft());

            Assert.True(manyVirtues.Coherence > oneVirtue.Coherence);
            Assert.Equal(oneVirtue.Disorder, manyVirtues.Disorder);
        }
    }
}
