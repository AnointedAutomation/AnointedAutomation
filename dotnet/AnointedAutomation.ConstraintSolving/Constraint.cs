// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.ConstraintSolving;

/// <summary>
/// A named linear constraint against a right-hand side.
/// </summary>
public sealed class Constraint
{
    /// <summary>
    /// Creates a new linear constraint.
    /// </summary>
    /// <param name="name">The constraint name.</param>
    /// <param name="expression">The linear expression on the left-hand side.</param>
    /// <param name="relation">The relation between the expression and the right-hand side.</param>
    /// <param name="rightHandSide">The right-hand side value.</param>
    public Constraint(string name, LinearExpression expression, Relation relation, long rightHandSide)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Constraint name cannot be null or whitespace.", nameof(name));
        }

        if (ReferenceEquals(expression, null))
        {
            throw new ArgumentNullException(nameof(expression));
        }

        Name = name;
        Expression = expression;
        Relation = relation;
        RightHandSide = rightHandSide;
    }

    /// <summary>
    /// The linear expression on the left-hand side.
    /// </summary>
    public LinearExpression Expression { get; }

    /// <summary>
    /// The constraint name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// The relation between the expression and the right-hand side.
    /// </summary>
    public Relation Relation { get; }

    /// <summary>
    /// The right-hand side value.
    /// </summary>
    public long RightHandSide { get; }
}
