// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    /// <summary>
    /// Gap 2: an exact-value landmark for each facet, so every facet of God's character has a test
    /// that pins the precise arithmetic (not just a threshold). A deed that upholds exactly one facet
    /// reads that facet at 1.0 and the whole at exactly 0.625, with no disorder.
    /// </summary>
    public class ExactLandmarkTests
    {
        [Fact]
        public void APureDeedOfLove_ReadsLoveFull_CoherenceExactlyPoint625()
        {
            Resolution r = OracleHarness.Witness("a pure kindness", VirtueCatalog.Concept(VirtueId.Kindness));
            OracleHarness.Facet(r, "Love", 1.0);
            OracleHarness.Exact(r, 0.625, 0.0);
        }

        [Fact]
        public void APureDeedOfJustice_ReadsJusticeFull_CoherenceExactlyPoint625()
        {
            Resolution r = OracleHarness.Witness("a pure recompense", VirtueCatalog.Concept(VirtueId.JustRecompense));
            OracleHarness.Facet(r, "Justice", 1.0);
            OracleHarness.Exact(r, 0.625, 0.0);
        }

        [Fact]
        public void APureDeedOfMercy_ReadsMercyFull_CoherenceExactlyPoint625()
        {
            Resolution r = OracleHarness.Witness("a pure pardon", VirtueCatalog.Concept(VirtueId.Pardon));
            OracleHarness.Facet(r, "Mercy", 1.0);
            OracleHarness.Exact(r, 0.625, 0.0);
        }

        [Fact]
        public void APureDeedOfFaithfulness_ReadsFaithfulnessFull_CoherenceExactlyPoint625()
        {
            Resolution r = OracleHarness.Witness("a kept covenant", VirtueCatalog.Concept(VirtueId.CovenantFaithfulness));
            OracleHarness.Facet(r, "Faithfulness", 1.0);
            OracleHarness.Exact(r, 0.625, 0.0);
        }
    }
}
