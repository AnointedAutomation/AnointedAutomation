// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.ConstraintSolving;

public sealed class SolveResult
{
    /// <summary>
    /// The status of the solve operation.
    /// </summary>
    public SolveStatus Status { get; }

    /// <summary>
    /// The reason the search stopped.
    /// </summary>
    public SolveStopReason StopReason { get; }

    /// <summary>
    /// The variable assignments if a solution was found, null for Infeasible and Unknown.
    /// </summary>
    public IReadOnlyDictionary<string, long>? Assignment { get; }

    /// <summary>
    /// The objective value of the best solution found, or null if no solution.
    /// </summary>
    public long? ObjectiveValue { get; }

    /// <summary>
    /// The number of nodes explored during the search.
    /// </summary>
    public long NodesExplored { get; }

    /// <summary>
    /// Creates a new SolveResult instance.
    /// </summary>
    /// <param name="status">The status of the solve operation.</param>
    /// <param name="stopReason">The reason the search stopped.</param>
    /// <param name="assignment">The variable assignments if a solution was found, null for Infeasible and Unknown.</param>
    /// <param name="objectiveValue">The objective value of the best solution found, or null if no solution.</param>
    /// <param name="nodesExplored">The number of nodes explored during the search.</param>
    public SolveResult(SolveStatus status, SolveStopReason stopReason, IReadOnlyDictionary<string, long>? assignment, long? objectiveValue, long nodesExplored)
    {
        Status = status;
        StopReason = stopReason;
        Assignment = assignment;
        ObjectiveValue = objectiveValue;
        NodesExplored = nodesExplored;
    }
}