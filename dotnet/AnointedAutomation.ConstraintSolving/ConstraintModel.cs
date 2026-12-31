// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;

namespace AnointedAutomation.ConstraintSolving;

public sealed class ConstraintModel
{
    private readonly List<IntVariable> _variables = new();
    private readonly List<Constraint> _constraints = new();
    private LinearExpression? _objective;
    private bool _objectiveSet;

    public IReadOnlyList<IntVariable> Variables => _variables.AsReadOnly();
    public IReadOnlyList<Constraint> Constraints => _constraints.AsReadOnly();

    public void AddVariable(string name, long lower, long upper)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Variable name cannot be null or whitespace.", nameof(name));

        if (lower > upper)
            throw new ArgumentException($"Lower bound ({lower}) must not be greater than upper bound ({upper}).", nameof(lower));

        var variable = new IntVariable(name, lower, upper, _variables.Count);
        _variables.Add(variable);
    }

    public void AddConstraint(string name, LinearExpression expression, Relation relation, long rightHandSide)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Constraint name cannot be null or whitespace.", nameof(name));

        if (expression.Terms.Count == 0)
            throw new ArgumentException("Constraint must have at least one term.", nameof(expression));

        foreach (var (coeff, var) in expression.Terms)
        {
            if (!_variables.Contains(var))
                throw new ArgumentException($"Variable '{var.Name}' does not belong to this model.", nameof(expression));
        }

        var constraint = new Constraint(expression, relation, rightHandSide);
        _constraints.Add(constraint);
    }

    public void SetObjective(LinearExpression expression, ObjectiveSense sense)
    {
        if (_objectiveSet)
            throw new InvalidOperationException("Objective has already been set. Call SetObjective only once.");

        foreach (var (coeff, var) in expression.Terms)
        {
            if (!_variables.Contains(var))
                throw new ArgumentException($"Variable '{var.Name}' does not belong to this model.", nameof(expression));
        }

        _objective = expression;
        _objectiveSet = true;
    }

    public SolveResult Solve(SolverLimits limits, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        if (limits.MaxNodes < 1)
            throw new ArgumentException("MaxNodes must be >= 1.", nameof(limits.MaxNodes));

        if (limits.MaxDuration.HasValue && limits.MaxDuration.Value <= TimeSpan.Zero)
            throw new ArgumentException("MaxDuration must be > 0 when set.", nameof(limits.MaxDuration));

        if (_objectiveSet == false)
            throw new InvalidOperationException("No objective has been set. Call SetObjective before Solve.");

        var search = new BranchAndBoundSearch(this, limits, timeProvider);
        return search.Run(cancellationToken);
    }
}