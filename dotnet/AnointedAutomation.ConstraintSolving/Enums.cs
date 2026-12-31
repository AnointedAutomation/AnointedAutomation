// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.ConstraintSolving;

public enum Relation
{
    LessOrEqual,
    Equal,
    GreaterOrEqual
}

public enum ObjectiveSense
{
    Minimize,
    Maximize
}

public enum SolveStatus
{
    Optimal,
    Feasible,
    Infeasible,
    Unknown
}

public enum SolveStopReason
{
    Completed,
    NodeLimit,
    TimeLimit,
    Canceled
}