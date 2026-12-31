// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.ConstraintSolving;

public sealed class Constraint
{
    public LinearExpression Expression { get; }
    public Relation Relation { get; }
    public long RightHandSide { get; }

    public Constraint(LinearExpression expression, Relation relation, long rightHSide)
    {
        Expression = expression;
        Relation = relation;
        RightHandSide = rightHSide;
    }
}