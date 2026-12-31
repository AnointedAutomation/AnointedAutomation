// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.ConstraintSolving;

public sealed class LinearExpression
{
    private readonly long _constant;
    private readonly IReadOnlyList<(long Coefficient, IntVariable Variable)> _terms;

    public LinearExpression(IReadOnlyList<(long Coefficient, IntVariable Variable)> terms, long constant)
    {
        _terms = terms;
        _constant = constant;
    }

    public IReadOnlyList<(long Coefficient, IntVariable Variable)> Terms => _terms;

    public long Constant => _constant;

    public static LinearExpression operator +(LinearExpression left, LinearExpression right)
    {
        var combinedTerms = new List<(long Coefficient, IntVariable Variable)>();
        combinedTerms.AddRange(left._terms);
        combinedTerms.AddRange(right._terms);
        return new LinearExpression(combinedTerms, left._constant + right._constant);
    }

    public static LinearExpression operator -(LinearExpression left, LinearExpression right)
    {
        var combinedTerms = new List<(long Coefficient, IntVariable Variable)>();
        combinedTerms.AddRange(left._terms);
        foreach (var (coeff, var) in right._terms)
        {
            combinedTerms.Add((-coeff, var));
        }
        return new LinearExpression(combinedTerms, left._constant - right._constant);
    }
}