// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-07-02 Jesus is King ✝️
// Stewarded by Alexander Fields

using System.Collections.Generic;
using Xunit;
using AnointedAutomation.Concepts.Epistemics;
using AnointedAutomation.Concepts.Reasoning;

namespace AnointedAutomation.Concepts.Tests.Epistemics
{
    public class FoundationalClaimTests
    {
        private static Proposition Causality()
        {
            return new Proposition(
                "EffectsHaveCauses",
                "Within the universe, effects have causes.",
                Testability.EmpiricallyTestable,
                TruthValue.True);
        }

        [Fact]
        public void FoundationalClaim_IsFalsifiableByDefinition()
        {
            // Even laws are held by faith: asserted, and open to being proven wrong. That is what
            // makes them scientific rather than decreed.
            FoundationalClaim causality = new FoundationalClaim(
                "Causality",
                "Within the universe, effects have causes.",
                LawDomain.IntraUniverse,
                new List<Proposition> { Causality() },
                new List<Proposition>(),
                0.99);

            Assert.True(causality.Falsifiable);
            Assert.Equal(0.99, causality.SurvivedFalsificationWeight);
            Assert.True(causality.AssertsProposition(Causality()));
            Assert.False(causality.DeniesProposition(Causality()));
        }

        [Fact]
        public void FoundationalClaim_ExistingConstructor_DefaultsToLawStatus()
        {
            FoundationalClaim causality = new FoundationalClaim(
                "Causality",
                "Within the universe, effects have causes.",
                LawDomain.IntraUniverse,
                new List<Proposition> { Causality() },
                new List<Proposition>(),
                0.99);

            Assert.Equal(EpistemicStatus.Law, causality.Status);
        }

        [Fact]
        public void FoundationalClaim_CanBeConstructedAsAConjecture()
        {
            FoundationalClaim collatz = new FoundationalClaim(
                "CollatzConjecture",
                "Every positive integer eventually reaches 1 under the Collatz map.",
                LawDomain.Unrestricted,
                new List<Proposition> { Causality() },
                new List<Proposition>(),
                0.0,
                EpistemicStatus.Conjecture);

            Assert.Equal(EpistemicStatus.Conjecture, collatz.Status);
        }

        [Fact]
        public void FoundationalClaim_ThrowsOnWeightOutOfRange()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new FoundationalClaim(
                "Causality",
                "s",
                LawDomain.IntraUniverse,
                new List<Proposition> { Causality() },
                new List<Proposition>(),
                1.5));
        }

        [Fact]
        public void FoundationalClaim_ThrowsWhenItTouchesNoPropositions()
        {
            Assert.Throws<System.ArgumentException>(() => new FoundationalClaim(
                "Empty",
                "s",
                LawDomain.IntraUniverse,
                new List<Proposition>(),
                new List<Proposition>(),
                0.5));
        }

        [Fact]
        public void FoundationalClaim_ThrowsOnNullArguments()
        {
            // The null is deliberate: the test proves the non-nullable parameter rejects it. A dynamic local
            // carries it to the call without a null literal.
            dynamic? nullArg = null;
            Assert.Throws<System.ArgumentException>(() => new FoundationalClaim(
                nullArg, "s", LawDomain.IntraUniverse,
                new List<Proposition> { Causality() }, new List<Proposition>(), 0.5));
            Assert.Throws<System.ArgumentNullException>(() => new FoundationalClaim(
                "Causality", "s", LawDomain.IntraUniverse,
                nullArg, new List<Proposition>(), 0.5));
            Assert.Throws<System.ArgumentNullException>(() => new FoundationalClaim(
                "Causality", "s", LawDomain.IntraUniverse,
                new List<Proposition> { Causality() }, nullArg, 0.5));
        }
    }
}
