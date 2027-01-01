// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.ConstraintSolving;

internal sealed class BranchAndBoundSearch
{
    private readonly ObjectiveSense _objectiveSense;
    private readonly long[] _bestValues;
    private readonly List<Constraint> _constraints;
    private readonly ConstraintModel _model;
    private readonly LinearExpression _objective;
    private long _bestObjectiveValue;
    private bool _hasIncumbent;
    private long _nodesExplored;

    public BranchAndBoundSearch(ConstraintModel model, LinearExpression objective, ObjectiveSense objectiveSense)
    {
        _model = model;
        _objective = objective;
        _objectiveSense = objectiveSense;
        _constraints = new List<Constraint>(model.Constraints);
        _nodesExplored = 0;
        _hasIncumbent = false;
        _bestObjectiveValue = 0;
        _bestValues = new long[model.Variables.Count];
    }

    public SolveResult Run()
    {
        int count = _model.Variables.Count;
        long[] lower = new long[count];
        long[] upper = new long[count];
        for (int i = 0; i < count; i++)
        {
            lower[i] = _model.Variables[i].Lower;
            upper[i] = _model.Variables[i].Upper;
        }

        Search(lower, upper);
        return BuildResult();
    }

    private static bool ApplyGreaterOrEqual(long[] lower, long[] upper, LinearExpression expression, Int128 right, ref bool changed)
    {
        Int128 sumMax = 0;
        foreach ((long Coefficient, IntVariable Variable) term in expression.Terms)
        {
            sumMax += MaximumTerm(term, lower, upper);
        }

        Int128 maxValue = expression.Constant + sumMax;
        if (maxValue < right)
        {
            return false;
        }

        foreach ((long Coefficient, IntVariable Variable) term in expression.Terms)
        {
            if (term.Coefficient == 0)
            {
                continue;
            }

            Int128 remainder = right - expression.Constant - sumMax + MaximumTerm(term, lower, upper);
            if (!TightenGreaterOrEqualTerm(lower, upper, term.Coefficient, term.Variable.Index, remainder, ref changed))
            {
                return false;
            }
        }

        return true;
    }

    private static bool ApplyLessOrEqual(long[] lower, long[] upper, LinearExpression expression, Int128 right, ref bool changed)
    {
        Int128 sumMin = 0;
        foreach ((long Coefficient, IntVariable Variable) term in expression.Terms)
        {
            sumMin += MinimumTerm(term, lower, upper);
        }

        Int128 minValue = expression.Constant + sumMin;
        if (minValue > right)
        {
            return false;
        }

        foreach ((long Coefficient, IntVariable Variable) term in expression.Terms)
        {
            if (term.Coefficient == 0)
            {
                continue;
            }

            Int128 remainder = right - expression.Constant - sumMin + MinimumTerm(term, lower, upper);
            if (!TightenLessOrEqualTerm(lower, upper, term.Coefficient, term.Variable.Index, remainder, ref changed))
            {
                return false;
            }
        }

        return true;
    }

    private SolveResult BuildResult()
    {
        if (!_hasIncumbent)
        {
            return new SolveResult(SolveStatus.Infeasible, SolveStopReason.Completed, null, null, _nodesExplored);
        }

        Dictionary<string, long> assignment = new Dictionary<string, long>();
        for (int i = 0; i < _model.Variables.Count; i++)
        {
            assignment[_model.Variables[i].Name] = _bestValues[i];
        }

        return new SolveResult(SolveStatus.Optimal, SolveStopReason.Completed, assignment, _bestObjectiveValue, _nodesExplored);
    }

    private static Int128 CeilingDivide(Int128 numerator, Int128 denominator)
    {
        Int128 quotient = numerator / denominator;
        Int128 remainder = numerator % denominator;
        if (remainder != 0 && ((remainder > 0) == (denominator > 0)))
        {
            quotient++;
        }

        return quotient;
    }

    private long ComputeObjective(long[] values)
    {
        Int128 total = _objective.Constant;
        foreach ((long Coefficient, IntVariable Variable) term in _objective.Terms)
        {
            total += (Int128)term.Coefficient * values[term.Variable.Index];
        }

        return (long)total;
    }

    private static int FindBranchVariable(long[] lower, long[] upper)
    {
        int branch = -1;
        long smallestWidth = long.MaxValue;
        for (int i = 0; i < lower.Length; i++)
        {
            long width = upper[i] - lower[i];
            if (width > 0 && width < smallestWidth)
            {
                smallestWidth = width;
                branch = i;
            }
        }

        return branch;
    }

    private static Int128 FloorDivide(Int128 numerator, Int128 denominator)
    {
        Int128 quotient = numerator / denominator;
        Int128 remainder = numerator % denominator;
        if (remainder != 0 && ((remainder > 0) != (denominator > 0)))
        {
            quotient--;
        }

        return quotient;
    }

    private bool IsImprovement(long value)
    {
        if (!_hasIncumbent)
        {
            return true;
        }

        if (_objectiveSense == ObjectiveSense.Minimize)
        {
            return value < _bestObjectiveValue;
        }

        return value > _bestObjectiveValue;
    }

    private static Int128 MaximumTerm((long Coefficient, IntVariable Variable) term, long[] lower, long[] upper)
    {
        return (Int128)term.Coefficient * (term.Coefficient > 0 ? upper[term.Variable.Index] : lower[term.Variable.Index]);
    }

    private static Int128 MinimumTerm((long Coefficient, IntVariable Variable) term, long[] lower, long[] upper)
    {
        return (Int128)term.Coefficient * (term.Coefficient > 0 ? lower[term.Variable.Index] : upper[term.Variable.Index]);
    }

    private bool Propagate(long[] lower, long[] upper)
    {
        bool changed;
        do
        {
            changed = false;
            if (_hasIncumbent && !PropagateObjectiveBound(lower, upper, ref changed))
            {
                return false;
            }

            if (!PropagateConstraints(lower, upper, ref changed))
            {
                return false;
            }
        }
        while (changed);

        return true;
    }

    private static bool PropagateConstraint(long[] lower, long[] upper, Constraint constraint, ref bool changed)
    {
        if (constraint.Relation == Relation.LessOrEqual)
        {
            return ApplyLessOrEqual(lower, upper, constraint.Expression, constraint.RightHandSide, ref changed);
        }

        if (constraint.Relation == Relation.GreaterOrEqual)
        {
            return ApplyGreaterOrEqual(lower, upper, constraint.Expression, constraint.RightHandSide, ref changed);
        }

        return ApplyLessOrEqual(lower, upper, constraint.Expression, constraint.RightHandSide, ref changed)
            && ApplyGreaterOrEqual(lower, upper, constraint.Expression, constraint.RightHandSide, ref changed);
    }

    private bool PropagateConstraints(long[] lower, long[] upper, ref bool changed)
    {
        foreach (Constraint constraint in _constraints)
        {
            if (!PropagateConstraint(lower, upper, constraint, ref changed))
            {
                return false;
            }
        }

        return true;
    }

    private bool PropagateObjectiveBound(long[] lower, long[] upper, ref bool changed)
    {
        if (_objectiveSense == ObjectiveSense.Minimize)
        {
            if (_bestObjectiveValue == long.MinValue)
            {
                return false;
            }

            return ApplyLessOrEqual(lower, upper, _objective, (Int128)_bestObjectiveValue - 1, ref changed);
        }

        if (_bestObjectiveValue == long.MaxValue)
        {
            return false;
        }

        return ApplyGreaterOrEqual(lower, upper, _objective, (Int128)_bestObjectiveValue + 1, ref changed);
    }

    private void RecordSolution(long[] values)
    {
        long objectiveValue = ComputeObjective(values);
        if (IsImprovement(objectiveValue))
        {
            _hasIncumbent = true;
            _bestObjectiveValue = objectiveValue;
            Array.Copy(values, _bestValues, values.Length);
        }
    }

    private void Search(long[] lower, long[] upper)
    {
        _nodesExplored++;
        if (!Propagate(lower, upper))
        {
            return;
        }

        int branch = FindBranchVariable(lower, upper);
        if (branch < 0)
        {
            RecordSolution(lower);
            return;
        }

        long high = upper[branch];
        long value = lower[branch];
        while (true)
        {
            long[] childLower = new long[lower.Length];
            long[] childUpper = new long[upper.Length];
            Array.Copy(lower, childLower, lower.Length);
            Array.Copy(upper, childUpper, upper.Length);
            childLower[branch] = value;
            childUpper[branch] = value;
            Search(childLower, childUpper);
            if (value == high)
            {
                break;
            }

            value++;
        }
    }

    private static bool TightenGreaterOrEqualTerm(long[] lower, long[] upper, long coefficient, int index, Int128 remainder, ref bool changed)
    {
        if (coefficient > 0)
        {
            Int128 newLower = CeilingDivide(remainder, coefficient);
            if (newLower > upper[index])
            {
                return false;
            }

            if (newLower > lower[index])
            {
                lower[index] = (long)newLower;
                changed = true;
            }

            return true;
        }

        Int128 newUpper = FloorDivide(remainder, coefficient);
        if (newUpper < lower[index])
        {
            return false;
        }

        if (newUpper < upper[index])
        {
            upper[index] = (long)newUpper;
            changed = true;
        }

        return true;
    }

    private static bool TightenLessOrEqualTerm(long[] lower, long[] upper, long coefficient, int index, Int128 remainder, ref bool changed)
    {
        if (coefficient > 0)
        {
            Int128 newUpper = FloorDivide(remainder, coefficient);
            if (newUpper < lower[index])
            {
                return false;
            }

            if (newUpper < upper[index])
            {
                upper[index] = (long)newUpper;
                changed = true;
            }

            return true;
        }

        Int128 newLower = CeilingDivide(remainder, coefficient);
        if (newLower > upper[index])
        {
            return false;
        }

        if (newLower > lower[index])
        {
            lower[index] = (long)newLower;
            changed = true;
        }

        return true;
    }
}
