// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-07-02 Jesus is King ✝️
// Stewarded by Alexander Fields

using System.Collections.Generic;
using Xunit;
using AnointedAutomation.Concepts.Epistemics;

namespace AnointedAutomation.Concepts.Tests.Epistemics
{
    public class TheologicalClaimTests
    {
        private static Proposition CreatedUniverse()
        {
            return new Proposition(
                "CreatedUniverse",
                "The universe was brought into being by something outside itself.",
                Testability.BeyondObservation);
        }

        [Fact]
        public void TheologicalClaim_CarriesSourceAndConfidence()
        {
            TheologicalClaim genesis = new TheologicalClaim(
                "In the beginning God created the heavens and the earth.",
                "Genesis 1:1",
                0.9,
                new List<Proposition> { CreatedUniverse() },
                new List<Proposition>());

            Assert.Equal("Genesis 1:1", genesis.Source);
            Assert.Equal(0.9, genesis.Confidence);
            Assert.True(genesis.AssertsProposition(CreatedUniverse()));
            Assert.False(genesis.DeniesProposition(CreatedUniverse()));
        }

        [Fact]
        public void TheologicalClaim_ThrowsWhenItTouchesNoPropositions()
        {
            Assert.Throws<System.ArgumentException>(() => new TheologicalClaim(
                "s", "src", 0.5, new List<Proposition>(), new List<Proposition>()));
        }

        [Fact]
        public void TheologicalClaim_ThrowsOnConfidenceOutOfRange()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new TheologicalClaim(
                "s", "src", -0.1,
                new List<Proposition> { CreatedUniverse() }, new List<Proposition>()));
        }

        [Fact]
        public void TheologicalClaim_ThrowsOnNullArguments()
        {
            // The null is deliberate: the test proves the non-nullable parameter rejects it. A dynamic local
            // carries it to the call without a null literal.
            dynamic? nullArg = null;
            Assert.Throws<System.ArgumentException>(() => new TheologicalClaim(
                nullArg, "src", 0.5, new List<Proposition> { CreatedUniverse() }, new List<Proposition>()));
            Assert.Throws<System.ArgumentException>(() => new TheologicalClaim(
                "s", nullArg, 0.5, new List<Proposition> { CreatedUniverse() }, new List<Proposition>()));
            Assert.Throws<System.ArgumentNullException>(() => new TheologicalClaim(
                "s", "src", 0.5, nullArg, new List<Proposition>()));
            Assert.Throws<System.ArgumentNullException>(() => new TheologicalClaim(
                "s", "src", 0.5, new List<Proposition> { CreatedUniverse() }, nullArg));
        }
    }
}
