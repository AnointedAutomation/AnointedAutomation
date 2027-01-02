// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Analyzers.Cli.Tests
{
    /// <summary>
    /// Covers the threshold math: the branch floor is 80% and the mutation floor is 80% of the diff's mutants,
    /// with the boundary values at, below and above the floor.
    /// </summary>
    public class GateThresholdsTests
    {
        /// <summary>
        /// Proves the branch floor is the hard number 0.80, so 80% is at the floor.
        /// </summary>
        [Fact]
        public void BranchCoverageFloor_IsExactlyEightyPercent()
        {
            Assert.Equal(0.80, GateThresholds.BranchCoverageFloor, 5);
        }

        /// <summary>
        /// Proves a branch coverage at the floor meets the gate, so exactly 80% passes.
        /// </summary>
        [Fact]
        public void MeetsBranchCoverageFloor_AtTheFloor()
        {
            Assert.True(GateThresholds.MeetsBranchCoverageFloor(0.80));
        }

        /// <summary>
        /// Proves a branch coverage below the floor fails the gate.
        /// </summary>
        [Fact]
        public void MeetsBranchCoverageFloor_BelowTheFloor()
        {
            Assert.False(GateThresholds.MeetsBranchCoverageFloor(0.799));
        }

        /// <summary>
        /// Proves a branch coverage above the floor passes the gate.
        /// </summary>
        [Fact]
        public void MeetsBranchCoverageFloor_AboveTheFloor()
        {
            Assert.True(GateThresholds.MeetsBranchCoverageFloor(0.801));
        }

        /// <summary>
        /// Proves the mutation floor is the hard number 0.80.
        /// </summary>
        [Fact]
        public void MutationScoreFloor_IsExactlyEightyPercent()
        {
            Assert.Equal(0.80, GateThresholds.MutationScoreFloor, 5);
        }

        /// <summary>
        /// Proves a mutation score at the floor meets the gate, so exactly 80% of the mutants passes.
        /// </summary>
        [Fact]
        public void MeetsMutationScoreFloor_AtTheFloor()
        {
            Assert.True(GateThresholds.MeetsMutationScoreFloor(GateThresholds.MutationScore(8, 10)));
        }

        /// <summary>
        /// Proves a mutation score below the floor fails the gate.
        /// </summary>
        [Fact]
        public void MeetsMutationScoreFloor_BelowTheFloor()
        {
            Assert.False(GateThresholds.MeetsMutationScoreFloor(GateThresholds.MutationScore(799, 1000)));
        }

        /// <summary>
        /// Proves a mutation score above the floor passes the gate.
        /// </summary>
        [Fact]
        public void MeetsMutationScoreFloor_AboveTheFloor()
        {
            Assert.True(GateThresholds.MeetsMutationScoreFloor(GateThresholds.MutationScore(801, 1000)));
        }

        /// <summary>
        /// Proves the mutation score of no mutants is full, so an exempt diff passes the mutation gate.
        /// </summary>
        [Fact]
        public void MutationScore_NoMutants_IsFull()
        {
            Assert.Equal(1.0, GateThresholds.MutationScore(0, 0), 5);
        }

        /// <summary>
        /// Proves a mutation count that is not a count fails with a clear error.
        /// </summary>
        [Fact]
        public void MutationScore_InvalidCounts_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GateThresholds.MutationScore(5, 3));
        }

        /// <summary>
        /// Proves a branch coverage that is not a number in [0, 1] fails with a clear error.
        /// </summary>
        [Fact]
        public void MeetsBranchCoverageFloor_InvalidValue_Throws()
        {
            Assert.Throws<ArgumentException>(() => GateThresholds.MeetsBranchCoverageFloor(double.NaN));
        }

        /// <summary>
        /// Proves a mutation score that is not a number in [0, 1] fails with a clear error.
        /// </summary>
        [Fact]
        public void MeetsMutationScoreFloor_InvalidValue_Throws()
        {
            Assert.Throws<ArgumentException>(() => GateThresholds.MeetsMutationScoreFloor(1.5));
        }
    }
}
