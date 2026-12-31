// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.ConstraintSolving;

/// <summary>
/// The relation of a linear constraint against its right-hand side.
/// </summary>
public enum Relation
{
    /// <summary>
    /// The expression is less than or equal to the right-hand side.
    /// </summary>
    LessOrEqual,

    /// <summary>
    /// The expression is equal to the right-hand side.
    /// </summary>
    Equal,

    /// <summary>
    /// The expression is greater than or equal to the right-hand side.
    /// </summary>
    GreaterOrEqual
}

/// <summary>
/// The direction of the objective.
/// </summary>
public enum ObjectiveSense
{
    /// <summary>
    /// Minimize the objective value.
    /// </summary>
    Minimize,

    /// <summary>
    /// Maximize the objective value.
    /// </summary>
    Maximize
}

/// <summary>
/// The outcome of a solve.
/// </summary>
public enum SolveStatus
{
    /// <summary>
    /// The search completed and the incumbent is the best possible assignment.
    /// </summary>
    Optimal,

    /// <summary>
    /// The search stopped before completion and the incumbent is feasible but not proven optimal.
    /// </summary>
    Feasible,

    /// <summary>
    /// The search completed and no assignment satisfies every constraint.
    /// </summary>
    Infeasible,

    /// <summary>
    /// The search stopped before completion without an assignment.
    /// </summary>
    Unknown
}

/// <summary>
/// The reason the search stopped.
/// </summary>
public enum SolveStopReason
{
    /// <summary>
    /// The search ran to completion.
    /// </summary>
    Completed,

    /// <summary>
    /// The search stopped at the node limit.
    /// </summary>
    NodeLimit,

    /// <summary>
    /// The search stopped at the time limit.
    /// </summary>
    TimeLimit,

    /// <summary>
    /// The search stopped because cancellation was requested.
    /// </summary>
    Canceled
}
