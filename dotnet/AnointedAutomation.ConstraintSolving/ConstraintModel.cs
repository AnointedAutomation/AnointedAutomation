// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace AnointedAutomation.ConstraintSolving;

/// <summary>
/// A finite-domain model of bounded integer variables, linear constraints and one objective.
/// </summary>
public sealed class ConstraintModel
{
    private readonly HashSet<string> _constraintNames = new HashSet<string>();
    private readonly List<Constraint> _constraints = new List<Constraint>();
    private readonly HashSet<string> _variableNames = new HashSet<string>();
    private readonly List<IntVariable> _variables = new List<IntVariable>();
    private ObjectiveSense _objectiveSense;
    private bool _objectiveSet;
    private LinearExpression? _objective;

    /// <summary>
    /// The constraints in the model.
    /// </summary>
    public IReadOnlyList<Constraint> Constraints => _constraints.AsReadOnly();

    /// <summary>
    /// The variables in the model, in insertion order.
    /// </summary>
    public IReadOnlyList<IntVariable> Variables => _variables.AsReadOnly();

    /// <summary>
    /// Adds a linear constraint to the model.
    /// </summary>
    /// <param name="name">The unique, non-whitespace constraint name.</param>
    /// <param name="expression">The linear expression on the left-hand side.</param>
    /// <param name="relation">The relation between the expression and the right-hand side.</param>
    /// <param name="rightHandSide">The right-hand side value.</param>
    /// <exception cref="ArgumentException">Thrown when the name is blank or already used, the expression is empty or uses a variable from another model, or the expression range overflows <see cref="long"/>.</exception>
    public void AddConstraint(string name, LinearExpression expression, Relation relation, long rightHandSide)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Constraint name cannot be null or whitespace.", nameof(name));
        }

        if (ReferenceEquals(expression, null))
        {
            throw new ArgumentNullException(nameof(expression));
        }

        if (!_constraintNames.Add(name))
        {
            throw new ArgumentException($"Constraint name '{name}' is already used.", nameof(name));
        }

        if (expression.Terms.Count == 0)
        {
            throw new ArgumentException("Constraint must have at least one term.", nameof(expression));
        }

        ValidateExpressionForModel(expression);
        ValidateExpressionRange(expression);

        _constraints.Add(new Constraint(name, expression, relation, rightHandSide));
    }

    /// <summary>
    /// Adds a bounded integer variable to the model.
    /// </summary>
    /// <param name="name">The unique, non-whitespace variable name.</param>
    /// <param name="lower">The inclusive lower bound.</param>
    /// <param name="upper">The inclusive upper bound.</param>
    /// <returns>The new variable.</returns>
    /// <exception cref="ArgumentException">Thrown when the name is blank, the name is already used, or the lower bound is above the upper bound.</exception>
    public IntVariable AddVariable(string name, long lower, long upper)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Variable name cannot be null or whitespace.", nameof(name));
        }

        if (!_variableNames.Add(name))
        {
            throw new ArgumentException($"Variable name '{name}' is already used.", nameof(name));
        }

        if (lower > upper)
        {
            throw new ArgumentException($"Lower bound ({lower}) must not be greater than upper bound ({upper}).", nameof(lower));
        }

        IntVariable variable = new IntVariable(name, lower, upper, _variables.Count);
        _variables.Add(variable);
        return variable;
    }

    /// <summary>
    /// Sets the single objective of the model.
    /// </summary>
    /// <param name="expression">The objective expression.</param>
    /// <param name="sense">The direction to optimize.</param>
    /// <exception cref="InvalidOperationException">Thrown when an objective is already set.</exception>
    /// <exception cref="ArgumentException">Thrown when the expression uses a variable from another model or its range overflows <see cref="long"/>.</exception>
    public void SetObjective(LinearExpression expression, ObjectiveSense sense)
    {
        if (_objectiveSet)
        {
            throw new InvalidOperationException("Objective has already been set. Call SetObjective only once.");
        }

        if (ReferenceEquals(expression, null))
        {
            throw new ArgumentNullException(nameof(expression));
        }

        ValidateExpressionForModel(expression);
        ValidateExpressionRange(expression);

        _objective = expression;
        _objectiveSense = sense;
        _objectiveSet = true;
    }

    /// <summary>
    /// Runs the branch-and-bound search to completion.
    /// </summary>
    /// <param name="limits">The solver limits. Must not be null.</param>
    /// <param name="timeProvider">The time source. Must not be null.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The solve result, with status Optimal or Infeasible and stop reason Completed.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="limits"/> or <paramref name="timeProvider"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when no objective has been set.</exception>
    public SolveResult Solve(SolverLimits limits, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        if (ReferenceEquals(limits, null))
        {
            throw new ArgumentNullException(nameof(limits));
        }

        if (ReferenceEquals(timeProvider, null))
        {
            throw new ArgumentNullException(nameof(timeProvider));
        }

        if (!_objectiveSet)
        {
            throw new InvalidOperationException("No objective has been set. Call SetObjective before Solve.");
        }

        BranchAndBoundSearch search = new BranchAndBoundSearch(this, GetObjective(), GetObjectiveSense());
        return search.Run();
    }

    /// <summary>
    /// Gets the objective expression.
    /// </summary>
    /// <returns>The objective expression.</returns>
    /// <exception cref="InvalidOperationException">Thrown when no objective has been set.</exception>
    internal LinearExpression GetObjective()
    {
        if (ReferenceEquals(_objective, null))
        {
            throw new InvalidOperationException("No objective has been set.");
        }

        return _objective;
    }

    /// <summary>
    /// Gets the objective sense.
    /// </summary>
    /// <returns>The objective sense.</returns>
    internal ObjectiveSense GetObjectiveSense()
    {
        return _objectiveSense;
    }

    private static void ValidateExpressionForModel(LinearExpression expression)
    {
        IntVariable? invalid = expression.Terms.Where(term => !_variables.Contains(term.Variable)).Select(term => term.Variable).FirstOrDefault();
        if (!ReferenceEquals(invalid, null))
        {
            throw new ArgumentException($"Variable '{invalid.Name}' does not belong to this model.", nameof(expression));
        }
    }

    private static void ValidateExpressionRange(LinearExpression expression)
    {
        Int128 minimum = expression.Constant;
        Int128 maximum = expression.Constant;
        foreach ((long Coefficient, IntVariable Variable) term in expression.Terms)
        {
            Int128 first = (Int128)term.Coefficient * term.Variable.Lower;
            Int128 second = (Int128)term.Coefficient * term.Variable.Upper;
            if (first <= second)
            {
                minimum += first;
                maximum += second;
            }
            else
            {
                minimum += second;
                maximum += first;
            }
        }

        if (minimum < long.MinValue || maximum > long.MaxValue)
        {
            throw new ArgumentException(
                $"Expression range [{minimum}, {maximum}] overflows the long range [{long.MinValue}, {long.MaxValue}].",
                nameof(expression));
        }
    }
}
