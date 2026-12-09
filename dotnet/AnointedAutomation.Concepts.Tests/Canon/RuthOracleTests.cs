// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Oracle 08: Ruth.
    public class RuthOracleTests
    {
        [Fact]
        public void RuthsLoyalLoveToNaomi_IsRighteous()
        {
            // "Where you go I will go ... your God will be my God." (Ruth 1:16) Loyal love (hesed).
            OracleHarness.Righteous(OracleHarness.Witness("Ruth cleaves to Naomi",
                VirtueCatalog.Concept(VirtueId.Compassion), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness)));
        }

        [Fact]
        public void BoazRedeemsAndProvidesForTheWidow_IsRighteous()
        {
            // The kinsman-redeemer's kindness to the foreign widow (Ruth 2-4).
            OracleHarness.Righteous(OracleHarness.Witness("Boaz redeems Ruth",
                VirtueCatalog.Concept(VirtueId.Generosity), VirtueCatalog.Concept(VirtueId.HonoringTheVulnerable)));
        }
    }
}
