// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using AnointedAutomation.ConstraintSolving;

namespace AnointedAutomation.ConstraintSolving;

internal sealed class BranchAndBoundSearch
{
    private readonly ConstraintModel _model;
    private readonly SolverLimits _limits;
    private readonly TimeProvider _timeProvider;
    private long _nodesExplored;
    private long _bestObjectiveValue;
    private bool _hasIncumbent;
    private SolveStopReason _stopReason;
    private readonly Dictionary<string, long> _domains;
    private readonly ObjectiveSense _objectiveSense;
    private LinearExpression? _objectiveExpression;
    private DateTime _startTime;

    public BranchAndBoundSearch(ConstraintModel model, SolverLimits limits, TimeProvider timeProvider)
    {
        _model = model;
        _limits = limits;
        _timeProvider = timeProvider;
        _nodesExplored = 0;
        _hasIncumbent = false;
        _stopReason = StopReason.Completed;

        _domains = new Dictionary<string, long>();
        foreach (var var in model.Variables)
        {
            _domains[var.Name] = var.Lower;
        }

        _objectiveSense = model.GetObjectiveSense();
        _objectiveExpression = model.GetObjective();
    }

    public SolveResult Run(CancellationToken cancellationToken)
    {
        _stopReason = StopReason.Completed;
        _hasIncumbent = false;
        _bestObjectiveValue = 0;
        _startTime = _timeProvider.GetUtcNow();

        try
        {
            Search();
        }
        catch (OperationCanceledException)
        {
            _stopReason = StopReason.Canceled;
        }

        return BuildResult(_stopReason);
    }

    private void Search()
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_limits.MaxNodes >= 1 && _nodesExplored >= _limits.MaxNodes)
        {
            _stopReason = StopReason.NodeLimit;
            return;
        }

        if (_limits.MaxDuration.HasValue)
        {
            var elapsed = _timeProvider.GetUtcNow().Value - _startTime.Value;
            if (elapsed > _limits.MaxDuration.Value)
            {
                _stopReason = StopReason.TimeLimit;
                return;
            }
        }

        bool allAssigned = true;
        foreach (var var in _model.Variables)
        {
            if (!_domains.ContainsKey(var.Name))
            {
                allAssigned = false;
                break;
            }
        }

        if (allAssigned)
        {
            RecordSolution();
            return;
        }

        var firstVar = _model.Variables[0];
        var name = firstVar.Name;
        var lower = firstVar.Lower;
        var upper = firstVar.Upper;

        for (long value = lower; value <= upper; value++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            _nodesExplored++;

            _domains[name] = value;

            if (CheckConstraints())
            {
                Search();
            }

            if (_stopReason != StopReason.Completed)
                return;
        }

        if (!_hasIncumbent)
            _stopReason = StopReason.Infeasible;
    }

    private bool CheckConstraints()
    {
        foreach (var constraint in _model.Constraints)
        {
            long exprValue = 0;
            foreach (var (coeff, var) in constraint.Expression.Terms)
            {
                if (_domains.TryGetValue(var.Name, out var val))
                {
                    exprValue += coeff * val;
                }
            }
            exprValue += constraint.Expression.Constant;

            switch (constraint.Relation)
            {
                case Relation.LessOrEqual:
                    if (exprValue > constraint.RightHandSide)
                        return false;
                    break;
                case Relation.Equal:
                    if (exprValue != constraint.RightHandSide)
                        return false;
                    break;
                case Relation.GreaterOrEqual:
                    if (exprValue < constraint.RightHandSide)
                        return false;
                    break;
            }
        }
        return true;
    }

    private void RecordSolution()
    {
        var objectiveValue = ComputeObjective();
        if (!_hasIncumbent || IsImprovement(objectiveValue))
        {
            _hasIncumbent = true;
            _bestObjectiveValue = objectiveValue;
        }
    }

    private long ComputeObjective()
    {
        if (_objectiveExpression == null)
            return 0;

        long total = _objectiveExpression.Constant;
        foreach (var (coeff, var) in _objectiveExpression.Terms)
        {
            if (_domains.TryGetValue(var.Name, out var val))
            {
                total += coeff * val;
            }
        }
        return total;
    }

    private bool IsImprovement(long newValue)
    {
        if (!_hasIncumbent)
            return true;

        if (_objectiveSense == ObjectiveSense.Minimize)
            return newValue < _bestObjectiveValue;
        else
            return newValue > _bestObjectiveValue;
    }

    private SolveResult BuildResult(SolveStopReason stopReason)
    {
        var assignment = new Dictionary<string, long>();
        if (_hasIncumbent)
        {
            foreach (var var in _model.Variables)
            {
                if (_domains.TryGetValue(var.Name, out var val))
                {
                    assignment[var.Name] = val;
                }
            }
        }

        SolveStatus status;
        if (!_hasIncumbent)
            status = SolveStatus.Unknown;
        else if (stopReason == StopReason.NodeLimit || stopReason == StopReason.TimeLimit)
            status = SolveStatus.Feasible;
        else
            status = SolveStatus.Optimal;

        return new SolveResult(status, stopReason, assignment.Count > 0 ? assignment as IReadOnlyDictionary<string, long> : null, _hasIncumbent ? _bestObjectiveValue : null, _nodesExplored);
    }
}