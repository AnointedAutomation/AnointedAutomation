// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.ConstraintSolving;

/// <summary>
/// A linear expression made of coefficients, variables and a constant.
/// </summary>
public sealed class LinearExpression
{
    private readonly long _constant;
    private readonly IReadOnlyList<(long Coefficient, IntVariable Variable)> _terms;

    /// <summary>
    /// Creates a new linear expression.
    /// </summary>
    /// <param name="terms">The coefficient and variable terms. A variable may appear only once.</param>
    /// <param name="constant">The constant term.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="terms"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when a term has a null variable or a variable is repeated.</exception>
    public LinearExpression(IReadOnlyList<(long Coefficient, IntVariable Variable)> terms, long constant)
    {
        if (ReferenceEquals(terms, null))
        {
            throw new ArgumentNullException(nameof(terms));
        }

        HashSet<IntVariable> seen = new HashSet<IntVariable>();
        for (int i = 0; i < terms.Count; i++)
        {
            (long Coefficient, IntVariable Variable) term = terms[i];
            if (ReferenceEquals(term.Variable, null))
            {
                throw new ArgumentException($"Term {i} has a null variable.", nameof(terms));
            }

            if (!seen.Add(term.Variable))
            {
                throw new ArgumentException($"Variable '{term.Variable.Name}' appears more than once.", nameof(terms));
            }
        }

        _terms = terms;
        _constant = constant;
    }

    /// <summary>
    /// The constant term.
    /// </summary>
    public long Constant => _constant;

    /// <summary>
    /// The coefficient and variable terms.
    /// </summary>
    public IReadOnlyList<(long Coefficient, IntVariable Variable)> Terms => _terms;
}
