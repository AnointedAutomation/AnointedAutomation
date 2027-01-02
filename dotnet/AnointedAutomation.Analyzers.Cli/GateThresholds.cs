// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// The threshold math of the gate: branch coverage must reach the floor, and the mutation score must reach
    /// the floor of the diff's mutants killed or justified equivalent.
    /// </summary>
    internal static class GateThresholds
    {
        /// <summary>
        /// The branch coverage floor of the gate: CLAUDE_TESTING.md asks for 80%+ branch on new code, so the
        /// floor is the hard number 0.80.
        /// </summary>
        public const double BranchCoverageFloor = 0.80;

        /// <summary>
        /// The mutation score floor of the gate: at least 80% of the diff's mutants must be killed or justified
        /// equivalent.
        /// </summary>
        public const double MutationScoreFloor = 0.80;

        /// <summary>
        /// Proves a branch coverage meets the floor, so a coverage below 80% fails the gate.
        /// </summary>
        /// <param name="branchCoverage">The branch coverage, a number in [0, 1].</param>
        /// <returns>True when the coverage is at or above the floor.</returns>
        /// <exception cref="ArgumentException">The coverage is not a number in [0, 1].</exception>
        public static bool MeetsBranchCoverageFloor(double branchCoverage)
        {
            if (double.IsNaN(branchCoverage) || branchCoverage < 0 || branchCoverage > 1)
            {
                throw new ArgumentException("The branch coverage must be a number in [0, 1].", nameof(branchCoverage));
            }

            return branchCoverage >= BranchCoverageFloor;
        }

        /// <summary>
        /// Proves a mutation score meets the floor, so a score below 80% fails the gate.
        /// </summary>
        /// <param name="mutationScore">The mutation score, a number in [0, 1].</param>
        /// <returns>True when the score is at or above the floor.</returns>
        /// <exception cref="ArgumentException">The score is not a number in [0, 1].</exception>
        public static bool MeetsMutationScoreFloor(double mutationScore)
        {
            if (double.IsNaN(mutationScore) || mutationScore < 0 || mutationScore > 1)
            {
                throw new ArgumentException("The mutation score must be a number in [0, 1].", nameof(mutationScore));
            }

            return mutationScore >= MutationScoreFloor;
        }

        /// <summary>
        /// Computes the mutation score: the share of the diff's mutants that were killed or justified
        /// equivalent.
        /// </summary>
        /// <param name="killed">The mutants that were killed or justified equivalent.</param>
        /// <param name="total">The total number of mutants.</param>
        /// <returns>The mutation score in [0, 1].</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="killed"/> is below 0 or above <paramref name="total"/>, or <paramref name="total"/> is below 0.</exception>
        public static double MutationScore(int killed, int total)
        {
            if (killed < 0 || total < 0 || killed > total)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(killed),
                    "The killed count must be between 0 and the total.");
            }

            if (total == 0)
            {
                return 1;
            }

            return (double)killed / (double)total;
        }
    }
}
