// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-10-03 Jesus is King ✝️
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests
{
    public class BondTests
    {
        [Fact]
        public void NewBond_IsUndecided_GateZero()
        {
            Bond bond = new Bond();

            Assert.Equal(Commitment.Unknown, bond.State);
            Assert.False(bond.IsCommitted);
            Assert.Equal(0, bond.Gate);
            Assert.Empty(bond.History);
        }

        [Fact]
        public void CommitAndWithdraw_AreAuditable()
        {
            Bond bond = new Bond().Commit("choose life").Withdraw("turned away").Commit("returned");

            Assert.Equal(1, bond.Gate);
            Assert.Equal(3, bond.History.Count);
            Assert.Equal(Commitment.Withdrawn, bond.History[1].State);
            Assert.Equal(2, bond.History[1].Sequence);
            Assert.Equal("turned away", bond.History[1].Reason);
        }

        [Fact]
        public void Commit_RequiresAReason()
        {
            // The null is deliberate: the test proves the non-nullable parameter rejects it. A dynamic local
            // carries it to the call without a null literal.
            dynamic? nullArg = null;
            Assert.Throws<System.ArgumentNullException>(() => { new Bond().Commit(nullArg); });
            Assert.Throws<System.ArgumentNullException>(() => new Bond().ShareWith(""));
        }

        [Fact]
        public void Condilectio_RequiresCommitmentPartiesAndADistinctThird()
        {
            Bond bond = new Bond().ShareWith("the neighbor");
            Assert.False(bond.IsCondilectio("husband", "wife"));

            bond.Commit("vowed");
            Assert.True(bond.IsCondilectio("husband", "wife"));
            Assert.False(bond.IsCondilectio("husband", null));
            Assert.False(bond.IsCondilectio("the neighbor", "wife"));
            Assert.False(new Bond().Commit("vowed").IsCondilectio("husband", "wife"));
        }

        [Fact]
        public void Commitment_ZeroIsUnknown()
        {
            Assert.Equal(Commitment.Unknown, default(Commitment));
        }
    }
}
