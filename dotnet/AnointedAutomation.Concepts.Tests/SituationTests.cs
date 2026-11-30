// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-06-11 Jesus is King ✝️
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests
{
    public class SituationTests
    {
        [Fact]
        public void With_ThenHas_ReturnsTrue()
        {
            Situation situation = new Situation();

            situation.With(new Need());

            Assert.True(situation.Has(new Need()));
        }

        [Fact]
        public void Has_UnknownCircumstance_ReturnsFalse()
        {
            // A circumstance never added simply does not hold.
            Situation situation = new Situation();

            Assert.False(situation.Has(new Circumstance("neverHeardOfIt")));
        }

        [Fact]
        public void With_ReturnsSameInstance_ForChaining()
        {
            Situation situation = new Situation();

            Situation chained = situation.With(new Circumstance("a")).With(new Circumstance("b"));

            Assert.Same(situation, chained);
        }

        [Fact]
        public void Constructor_WithDescription_SetsDescription()
        {
            Situation situation = new Situation("A stranger lies beaten by the road.");

            Assert.Equal("A stranger lies beaten by the road.", situation.Description);
        }

        [Fact]
        public void Circumstances_ArePopulated_AfterWith()
        {
            Situation situation = new Situation().With(new Circumstance("a")).With(new Circumstance("b"));

            Assert.Equal(2, situation.Circumstances.Count);
        }

        [Fact]
        public void ANamedCircumstance_MatchesANovelOneOfTheSameName()
        {
            // A typed circumstance and a directly-named one are the same state when they share a name.
            Situation situation = new Situation().With(new Hunger());

            Assert.True(situation.Has(new Circumstance("hungry")));
        }

        [Fact]
        public void ANovelCircumstance_NeverNamedInScripture_Works()
        {
            // The world is open-ended; any circumstance can be expressed.
            Situation situation = new Situation().With(new Circumstance("quantumComputerMalfunctioned"));

            Assert.True(situation.Has(new Circumstance("quantumComputerMalfunctioned")));
        }

        // EDGE CASE TESTS

        [Fact]
        public void With_WithNullCircumstance_ThrowsArgumentNullException()
        {
            // The null is deliberate: the test proves the non-nullable parameter rejects it. A dynamic local
            // carries it to the call without a null literal.
            dynamic? nullArg = null;
            Situation situation = new Situation();

            Assert.Throws<System.ArgumentNullException>(() => { situation.With(nullArg); });
        }

        [Fact]
        public void Has_WithNullCircumstance_ThrowsArgumentNullException()
        {
            // The null is deliberate: the test proves the non-nullable parameter rejects it. A dynamic local
            // carries it to the call without a null literal.
            dynamic? nullArg = null;
            Situation situation = new Situation();

            Assert.Throws<System.ArgumentNullException>(() => { situation.Has(nullArg); });
        }

        [Fact]
        public void Circumstance_WithNullName_ThrowsArgumentNullException()
        {
            // The null is deliberate: the test proves the non-nullable parameter rejects it. A dynamic local
            // carries it to the call without a null literal.
            dynamic? nullArg = null;
            Assert.Throws<System.ArgumentNullException>(() => { new Circumstance(nullArg); });
        }

        [Fact]
        public void With_UnicodeCircumstanceName_Works()
        {
            Situation situation = new Situation().With(new Circumstance("σε ανάγκη 需要"));

            Assert.True(situation.Has(new Circumstance("σε ανάγκη 需要")));
        }
    }
}
