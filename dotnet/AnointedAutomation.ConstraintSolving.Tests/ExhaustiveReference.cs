// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.ConstraintSolving.Tests
{
    /// <summary>
    /// The best assignment found by enumerating every variable assignment.
    /// </summary>
    internal sealed class ExhaustiveResult
    {
        /// <summary>
        /// The best assignment, or null when no assignment satisfies every constraint.
        /// </summary>
        public Dictionary<string, long>? Assignment { get; set; }

        /// <summary>
        /// True when at least one assignment satisfies every constraint.
        /// </summary>
        public bool HasSolution { get; set; }

        /// <summary>
        /// The best objective value, or null when there is no solution.
        /// </summary>
        public long? ObjectiveValue { get; set; }
    }

    /// <summary>
    /// An independent reference solver that enumerates every assignment of a small model.
    /// </summary>
    internal static class ExhaustiveReference
    {
        /// <summary>
        /// Enumerates every assignment of the model in variable-insertion, ascending-value order and returns the first optimum.
        /// </summary>
        /// <param name="model">The model to solve.</param>
        /// <returns>The best assignment and objective value.</returns>
        public static ExhaustiveResult Solve(ConstraintModel model)
        {
            ExhaustiveResult result = new ExhaustiveResult();
            long[] values = new long[model.Variables.Count];
            Enumerate(model, model.GetObjective(), model.GetObjectiveSense(), 0, values, result);
            return result;
        }

        private static void Enumerate(ConstraintModel model, LinearExpression objective, ObjectiveSense sense, int index, long[] values, ExhaustiveResult result)
        {
            if (index == model.Variables.Count)
            {
                if (!Satisfies(model, values))
                {
                    return;
                }

                long objectiveValue = Evaluate(objective, values);
                if (result.HasSolution && !IsBetter(objectiveValue, result.ObjectiveValue!.Value, sense))
                {
                    return;
                }

                Dictionary<string, long> assignment = new Dictionary<string, long>();
                for (int i = 0; i < model.Variables.Count; i++)
                {
                    assignment[model.Variables[i].Name] = values[i];
                }

                result.HasSolution = true;
                result.ObjectiveValue = objectiveValue;
                result.Assignment = assignment;
                return;
            }

            IntVariable variable = model.Variables[index];
            long value = variable.Lower;
            while (true)
            {
                values[index] = value;
                Enumerate(model, objective, sense, index + 1, values, result);
                if (value == variable.Upper)
                {
                    break;
                }

                value++;
            }
        }

        private static long Evaluate(LinearExpression expression, long[] values)
        {
            Int128 total = expression.Constant;
            foreach ((long Coefficient, IntVariable Variable) term in expression.Terms)
            {
                total += (Int128)term.Coefficient * values[term.Variable.Index];
            }

            return (long)total;
        }

        private static bool IsBetter(long candidate, long current, ObjectiveSense sense)
        {
            if (sense == ObjectiveSense.Minimize)
            {
                return candidate < current;
            }

            return candidate > current;
        }

        private static bool Satisfies(ConstraintModel model, long[] values)
        {
            foreach (Constraint constraint in model.Constraints)
            {
                long left = Evaluate(constraint.Expression, values);
                if (constraint.Relation == Relation.LessOrEqual && left > constraint.RightHandSide)
                {
                    return false;
                }

                if (constraint.Relation == Relation.Equal && left != constraint.RightHandSide)
                {
                    return false;
                }

                if (constraint.Relation == Relation.GreaterOrEqual && left < constraint.RightHandSide)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
