// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using Xunit;

namespace AnointedAutomation.ConstraintSolving.Tests
{
    /// <summary>
    /// Tests the constraint model, its validation and the branch-and-bound search.
    /// </summary>
    public class ConstraintModelTests
    {
        /// <summary>
        /// Proves that adding a constraint whose expression range overflows the long range throws, so the search never computes an overflowing value.
        /// </summary>
        [Fact]
        public void AddConstraint_RangeOverflowsLong_Throws()
        {
            ConstraintModel model = new ConstraintModel();
            IntVariable x = model.AddVariable("x", long.MaxValue - 1, long.MaxValue);
            LinearExpression expression = new LinearExpression(new (long, IntVariable)[] { (2L, x) }, 0);

            Assert.Throws<ArgumentException>(() => model.AddConstraint("c", expression, Relation.LessOrEqual, 0));
        }

        /// <summary>
        /// Proves that a duplicate variable name is refused, so assignments are keyed by unique names.
        /// </summary>
        [Fact]
        public void AddVariable_DuplicateName_Throws()
        {
            ConstraintModel model = new ConstraintModel();
            model.AddVariable("x", 0, 1);

            Assert.Throws<ArgumentException>(() => model.AddVariable("x", 0, 1));
        }

        /// <summary>
        /// Proves that a lower bound above the upper bound is refused at the boundary where lower equals upper plus one.
        /// </summary>
        [Fact]
        public void AddVariable_LowerAboveUpper_Throws()
        {
            ConstraintModel model = new ConstraintModel();

            Assert.Throws<ArgumentException>(() => model.AddVariable("x", 5, 4));
        }

        /// <summary>
        /// Proves that an equality constraint is satisfied by the returned assignment.
        /// </summary>
        [Fact]
        public void Equality_Constraint_Satisfied()
        {
            ConstraintModel model = new ConstraintModel();
            IntVariable x = model.AddVariable("x", 0, 5);
            IntVariable y = model.AddVariable("y", 0, 5);
            LinearExpression sum = new LinearExpression(new (long, IntVariable)[] { (1L, x), (1L, y) }, 0);
            model.AddConstraint("sum", sum, Relation.Equal, 4);
            model.SetObjective(new LinearExpression(new (long, IntVariable)[] { (1L, x) }, 0), ObjectiveSense.Maximize);

            SolveResult result = SolveModel(model);

            Assert.Equal(SolveStatus.Optimal, result.Status);
            Assert.NotNull(result.Assignment);
            Assert.Equal(4L, result.Assignment["x"] + result.Assignment["y"]);
            Assert.Equal(4L, result.ObjectiveValue);
        }

        /// <summary>
        /// Proves that an infeasible model reports status Infeasible with stop reason Completed and no assignment.
        /// </summary>
        [Fact]
        public void Infeasible_Reported()
        {
            ConstraintModel model = new ConstraintModel();
            IntVariable x = model.AddVariable("x", 0, 2);
            model.AddConstraint("lower", new LinearExpression(new (long, IntVariable)[] { (1L, x) }, 0), Relation.GreaterOrEqual, 3);
            model.SetObjective(new LinearExpression(new (long, IntVariable)[] { (1L, x) }, 0), ObjectiveSense.Maximize);

            SolveResult result = SolveModel(model);

            Assert.Equal(SolveStatus.Infeasible, result.Status);
            Assert.Equal(SolveStopReason.Completed, result.StopReason);
            Assert.Null(result.Assignment);
            Assert.Null(result.ObjectiveValue);
        }

        /// <summary>
        /// Proves that a minimization returns the same objective value as the exhaustive reference solver.
        /// </summary>
        [Fact]
        public void Minimize_MatchesExhaustive()
        {
            ConstraintModel model = new ConstraintModel();
            IntVariable x = model.AddVariable("x", 0, 5);
            IntVariable y = model.AddVariable("y", 0, 5);
            LinearExpression sum = new LinearExpression(new (long, IntVariable)[] { (1L, x), (1L, y) }, 0);
            model.AddConstraint("atLeast", sum, Relation.GreaterOrEqual, 2);
            model.SetObjective(new LinearExpression(new (long, IntVariable)[] { (3L, x), (2L, y) }, 0), ObjectiveSense.Minimize);

            SolveResult result = SolveModel(model);
            ExhaustiveResult expected = ExhaustiveReference.Solve(model);

            Assert.Equal(SolveStatus.Optimal, result.Status);
            Assert.Equal(expected.ObjectiveValue, result.ObjectiveValue);
            Assert.NotNull(result.Assignment);
            Assert.True(result.Assignment["x"] + result.Assignment["y"] >= 2);
        }

        /// <summary>
        /// Proves that solving without an objective throws InvalidOperationException.
        /// </summary>
        [Fact]
        public void Solve_NoObjective_Throws()
        {
            ConstraintModel model = new ConstraintModel();
            model.AddVariable("x", 0, 1);

            Assert.Throws<InvalidOperationException>(
                () => model.Solve(new SolverLimits(100, null), TimeProvider.System, CancellationToken.None));
        }

        /// <summary>
        /// Proves that tied optima resolve to the first optimum in variable-insertion, ascending-value order and stay deterministic across runs.
        /// </summary>
        [Fact]
        public void TiedOptima_DeterministicFirst()
        {
            ConstraintModel model = new ConstraintModel();
            IntVariable x = model.AddVariable("x", 0, 3);
            IntVariable y = model.AddVariable("y", 0, 3);
            LinearExpression sum = new LinearExpression(new (long, IntVariable)[] { (1L, x), (1L, y) }, 0);
            model.AddConstraint("limit", sum, Relation.LessOrEqual, 3);
            model.SetObjective(sum, ObjectiveSense.Maximize);

            SolveResult first = SolveModel(model);
            SolveResult second = SolveModel(model);

            Assert.Equal(SolveStatus.Optimal, first.Status);
            Assert.NotNull(first.Assignment);
            Assert.NotNull(second.Assignment);
            Assert.Equal(0L, first.Assignment["x"]);
            Assert.Equal(3L, first.Assignment["y"]);
            Assert.Equal(first.Assignment["x"], second.Assignment["x"]);
            Assert.Equal(first.Assignment["y"], second.Assignment["y"]);
        }

        /// <summary>
        /// Proves that the two-resource allocation fixture returns status Optimal with the same optimum as the exhaustive reference solver.
        /// </summary>
        [Fact]
        public void TwoResourceAllocation_MatchesExhaustive()
        {
            ConstraintModel model = new ConstraintModel();
            IntVariable x = model.AddVariable("x", 0, 10);
            IntVariable y = model.AddVariable("y", 0, 10);
            LinearExpression resourceOne = new LinearExpression(new (long, IntVariable)[] { (2L, x), (3L, y) }, 0);
            LinearExpression resourceTwo = new LinearExpression(new (long, IntVariable)[] { (1L, x), (1L, y) }, 0);
            model.AddConstraint("resourceOne", resourceOne, Relation.LessOrEqual, 12);
            model.AddConstraint("resourceTwo", resourceTwo, Relation.LessOrEqual, 5);
            model.SetObjective(new LinearExpression(new (long, IntVariable)[] { (5L, x), (4L, y) }, 0), ObjectiveSense.Maximize);

            SolveResult result = SolveModel(model);
            ExhaustiveResult expected = ExhaustiveReference.Solve(model);

            Assert.Equal(SolveStatus.Optimal, result.Status);
            Assert.Equal(expected.ObjectiveValue, result.ObjectiveValue);
            Assert.NotNull(result.Assignment);
            long xValue = result.Assignment["x"];
            long yValue = result.Assignment["y"];
            Assert.True(2 * xValue + 3 * yValue <= 12);
            Assert.True(xValue + yValue <= 5);
            Assert.Equal(5 * xValue + 4 * yValue, expected.ObjectiveValue);
        }

        private static SolveResult SolveModel(ConstraintModel model)
        {
            return model.Solve(new SolverLimits(100000, null), TimeProvider.System, CancellationToken.None);
        }
    }
}
