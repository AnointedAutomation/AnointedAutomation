// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using AnointedAutomation.Concepts.Conscience;
using Xunit;

namespace AnointedAutomation.Concepts.Tests
{
    /// <summary>
    /// Proves the deterministic gate answers from the sin and virtue catalogs alone: a catalogued sin
    /// blocks, a catalogued virtue allows, and anything the catalogs do not settle needs judgment.
    /// </summary>
    public sealed class ConscienceGateTests
    {
        /// <summary>A trait that names a catalogued sin blocks, and the result names that sin.</summary>
        [Fact]
        public void Check_SinTrait_Blocks()
        {
            ConscienceResult result = ConscienceGate.Check(ConscienceKit.Action(traits: new[] { "DeceivingYourNeighbor" }));

            Assert.Equal(ConscienceVerdict.Block, result.Verdict);
            Assert.Equal(ConscienceSource.Gate, result.Source);
            Assert.Contains(SinId.DeceivingYourNeighbor, result.Sins);
            Assert.False(result.IsAllowed);
        }

        /// <summary>A trait that names a catalogued virtue allows, with no repetition of the sin catalog.</summary>
        [Fact]
        public void Check_VirtueTrait_Allows()
        {
            ConscienceResult result = ConscienceGate.Check(ConscienceKit.Action(traits: new[] { "Kindness" }));

            Assert.Equal(ConscienceVerdict.Allow, result.Verdict);
            Assert.Equal(ConscienceSource.Gate, result.Source);
            Assert.True(result.IsAllowed);
        }

        /// <summary>A sin outweighs a virtue in the same action, because love does not do the sin.</summary>
        [Fact]
        public void Check_SinAndVirtue_Blocks()
        {
            ConscienceResult result = ConscienceGate.Check(ConscienceKit.Action(traits: new[] { "Kindness", "Stealing" }));

            Assert.Equal(ConscienceVerdict.Block, result.Verdict);
            Assert.Contains(SinId.Stealing, result.Sins);
        }

        /// <summary>A trait the catalogs do not name needs judgment; the gate never guesses.</summary>
        [Fact]
        public void Check_UnknownTrait_NeedsJudgment()
        {
            ConscienceResult result = ConscienceGate.Check(ConscienceKit.Action(traits: new[] { "SpendsMoney" }));

            Assert.Equal(ConscienceVerdict.NeedsJudgment, result.Verdict);
            Assert.Equal(ConscienceSource.Gate, result.Source);
            Assert.False(result.IsAllowed);
        }

        /// <summary>An action with no traits has nothing the gate can answer, so it needs judgment.</summary>
        [Fact]
        public void Check_NoTraits_NeedsJudgment()
        {
            ConscienceResult result = ConscienceGate.Check(ConscienceKit.Action());

            Assert.Equal(ConscienceVerdict.NeedsJudgment, result.Verdict);
        }

        /// <summary>A null action is refused, so no caller gets a silent clearance.</summary>
        [Fact]
        public void Check_NullAction_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(() => ConscienceGate.Check(null!));
        }
    }
}
