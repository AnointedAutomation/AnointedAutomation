// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests.Canon
{
    // Oracle 13: Jubilees (Ethiopic-unique). The heavenly tablets hold law, history, and judgment as
    // one record, the source of the engine's HeavenlyTablets substrate.
    [Trait("Canon", "EthiopicNonLoadBearing")]
    public class JubileesOracleTests
    {
        [Fact]
        public void TheDecreedOrderOfCreation_IsGood()
        {
            // Creation and its seasons are ordained and written on the heavenly tablets (Jubilees 2).
            OracleHarness.DivineAct(OracleHarness.Witness("the decreed order of creation",
                VirtueCatalog.Concept(VirtueId.CreationOrder), VirtueCatalog.Concept(VirtueId.CovenantFaithfulness)));
        }

        [Fact]
        public void KeepingTheAppointedCovenant_IsRighteous()
        {
            // The feasts and the covenant are ordained on the tablets; keeping them is righteous (Jub 6).
            OracleHarness.Righteous(OracleHarness.Witness("keeping the appointed covenant",
                VirtueCatalog.Concept(VirtueId.Worship), VirtueCatalog.Concept(VirtueId.ObedienceToGod)));
        }

        [Fact]
        public void TransgressingTheDecreedOrder_IsSin()
        {
            // To transgress what is written and ordained is to rebel (Jubilees).
            OracleHarness.Sin(OracleHarness.Witness("transgressing the decree", new Disobedience()));
        }
    }
}
