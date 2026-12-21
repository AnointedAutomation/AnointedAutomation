// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnointedAutomation.Algorithms.Graphs;
using AnointedAutomation.StateMachines;

namespace AnointedAutomation.Workflows
{
    /// <summary>
    /// An immutable dependency graph of workflow steps that advances one event at a time against a snapshot.
    /// The library never runs a step.
    /// </summary>
    public sealed class WorkflowGraph
    {
        private static readonly StateMachineDefinition<StepStatus, StepEvent> StepTransitions = BuildStepTransitions();
        private readonly IReadOnlyList<string>[] dependents;
        private readonly Dictionary<string, int> indexById;
        private readonly IReadOnlyList<string>[] prerequisites;

        private readonly IReadOnlyList<string> stepIds;

        private WorkflowGraph(
            IReadOnlyList<string> stepIds,
            IReadOnlyList<string>[] prerequisites,
            IReadOnlyList<string>[] dependents,
            Dictionary<string, int> indexById)
        {
            this.stepIds = stepIds;
            this.prerequisites = prerequisites;
            this.dependents = dependents;
            this.indexById = indexById;
        }

        /// <summary>
        /// Gets every step identifier in stable topological order: prerequisites before their dependents, with ties in declaration order.
        /// </summary>
        public IReadOnlyList<string> StepIds
        {
            get { return stepIds; }
        }

        /// <summary>
        /// Applies one event to one step and returns a new snapshot. Failing a step marks every transitive Pending dependent as Blocked.
        /// </summary>
        /// <param name="snapshot">The current workflow snapshot.</param>
        /// <param name="stepId">The identifier of the step to advance.</param>
        /// <param name="stepEvent">The event to apply: Start, Succeed or Fail.</param>
        /// <returns>A new snapshot with the change applied.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="snapshot"/> or <paramref name="stepId"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="stepId"/> is empty, white space or not in this graph; the snapshot has different step identifiers; the event is Block or not a defined event; or the snapshot has a different set of step identifiers.</exception>
        /// <exception cref="WorkflowTransitionException">The step does not accept the event in its current status, or Start is given before every prerequisite is Succeeded.</exception>
        public WorkflowSnapshot Apply(WorkflowSnapshot snapshot, string stepId, StepEvent stepEvent)
        {
            RequireSnapshot(snapshot, nameof(snapshot));
            int stepIndex = ResolveStepIndex(stepId, stepEvent);

            StepStatus currentStatus = snapshot.StatusOf(stepId);
            TransitionResult<StepStatus, StepEvent> result = StepTransitions.Fire(currentStatus, stepEvent);
            if (result.Outcome != TransitionOutcome.Accepted)
            {
                throw new WorkflowTransitionException(stepId, currentStatus, stepEvent);
            }

            RequirePrerequisitesMet(stepIndex, stepId, currentStatus, stepEvent, snapshot);

            Dictionary<string, StepStatus> statuses = CopyStatuses(snapshot);
            statuses[stepId] = result.ResultingState;

            if (stepEvent == StepEvent.Fail)
            {
                BlockDependents(stepIndex, statuses);
            }

            return new WorkflowSnapshot(statuses);
        }

        /// <summary>
        /// Creates a graph from its steps after checking the whole definition for duplicate identifiers, unknown prerequisites and cycles.
        /// </summary>
        /// <param name="steps">The workflow steps in declaration order.</param>
        /// <returns>The created graph.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="steps"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="steps"/> contains null.</exception>
        /// <exception cref="WorkflowDefinitionException">The definition has one or more problems; every problem is listed in the exception.</exception>
        public static WorkflowGraph Create(IEnumerable<WorkflowStep> steps)
        {
            if (steps == null)
            {
                throw new ArgumentNullException(nameof(steps));
            }

            List<WorkflowStep> uniqueSteps = new List<WorkflowStep>();
            Dictionary<string, int> declarationIndexById = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, WorkflowStep> stepById = new Dictionary<string, WorkflowStep>(StringComparer.Ordinal);
            List<WorkflowProblem> problems = new List<WorkflowProblem>();
            CollectUniqueSteps(steps, uniqueSteps, declarationIndexById, stepById, problems);

            List<int> edgeFrom = new List<int>();
            List<int> edgeTo = new List<int>();
            CollectEdges(uniqueSteps, declarationIndexById, problems, edgeFrom, edgeTo);

            int[] order;
            int[] cycle;
            bool ordered = TopologicalSort.TryStableOrder(
                uniqueSteps.Count,
                edgeFrom.ToArray(),
                edgeTo.ToArray(),
                out order,
                out cycle);
            if (!ordered)
            {
                AddCycleProblem(cycle, uniqueSteps, problems);
            }

            if (problems.Count > 0)
            {
                throw new WorkflowDefinitionException(problems);
            }

            string[] orderedIds = new string[order.Length];
            Dictionary<string, int> orderedIndexById = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < order.Length; i++)
            {
                string id = uniqueSteps[order[i]].Id;
                orderedIds[i] = id;
                orderedIndexById.Add(id, i);
            }

            return BuildGraph(orderedIds, orderedIndexById, stepById);
        }

        /// <summary>
        /// Creates a snapshot with every step Pending.
        /// </summary>
        /// <returns>The new snapshot.</returns>
        public WorkflowSnapshot CreateSnapshot()
        {
            Dictionary<string, StepStatus> statuses = new Dictionary<string, StepStatus>(StringComparer.Ordinal);
            for (int i = 0; i < stepIds.Count; i++)
            {
                statuses.Add(stepIds[i], StepStatus.Pending);
            }

            return new WorkflowSnapshot(statuses);
        }

        /// <summary>
        /// Returns the Pending steps whose prerequisites are all Succeeded, in stable topological order.
        /// </summary>
        /// <param name="snapshot">The current workflow snapshot.</param>
        /// <returns>The ready step identifiers, in topological order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="snapshot"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="snapshot"/> has different step identifiers from this graph.</exception>
        public IReadOnlyList<string> GetReadySteps(WorkflowSnapshot snapshot)
        {
            RequireSnapshot(snapshot, nameof(snapshot));

            List<string> ready = new List<string>();
            for (int i = 0; i < stepIds.Count; i++)
            {
                string stepId = stepIds[i];
                if (snapshot.StatusOf(stepId) != StepStatus.Pending)
                {
                    continue;
                }

                bool allSucceeded = true;
                IReadOnlyList<string> stepPrerequisites = prerequisites[i];
                for (int j = 0; j < stepPrerequisites.Count; j++)
                {
                    if (snapshot.StatusOf(stepPrerequisites[j]) != StepStatus.Succeeded)
                    {
                        allSucceeded = false;
                        break;
                    }
                }

                if (allSucceeded)
                {
                    ready.Add(stepId);
                }
            }

            return ready.AsReadOnly();
        }

        /// <summary>
        /// Returns true when no step is Pending or Running.
        /// </summary>
        /// <param name="snapshot">The workflow snapshot to check.</param>
        /// <returns>True when every step is Succeeded, Failed or Blocked; otherwise false.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="snapshot"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="snapshot"/> has different step identifiers from this graph.</exception>
        public bool IsFinished(WorkflowSnapshot snapshot)
        {
            RequireSnapshot(snapshot, nameof(snapshot));

            for (int i = 0; i < stepIds.Count; i++)
            {
                StepStatus status = snapshot.StatusOf(stepIds[i]);
                if (status == StepStatus.Pending || status == StepStatus.Running)
                {
                    return false;
                }
            }

            return true;
        }

        private static void AddCycleProblem(int[] cycle, List<WorkflowStep> uniqueSteps, List<WorkflowProblem> problems)
        {
            string[] cycleIds = new string[cycle.Length];
            for (int i = 0; i < cycle.Length; i++)
            {
                cycleIds[i] = uniqueSteps[cycle[i]].Id;
            }

            problems.Add(new WorkflowProblem("cycle", cycleIds));
        }

        private void BlockDependents(int stepIndex, Dictionary<string, StepStatus> statuses)
        {
            Queue<int> queue = new Queue<int>();
            queue.Enqueue(stepIndex);
            while (queue.Count > 0)
            {
                int currentIndex = queue.Dequeue();
                IReadOnlyList<string> stepDependents = dependents[currentIndex];
                for (int i = 0; i < stepDependents.Count; i++)
                {
                    string dependentId = stepDependents[i];
                    int dependentIndex = indexById[dependentId];
                    if (statuses[dependentId] == StepStatus.Pending)
                    {
                        TransitionResult<StepStatus, StepEvent> blocked = StepTransitions.Fire(StepStatus.Pending, StepEvent.Block);
                        if (blocked.Outcome != TransitionOutcome.Accepted)
                        {
                            throw new WorkflowTransitionException(dependentId, StepStatus.Pending, StepEvent.Block);
                        }

                        statuses[dependentId] = blocked.ResultingState;
                        queue.Enqueue(dependentIndex);
                    }
                }
            }
        }

        private static WorkflowGraph BuildGraph(string[] orderedIds, Dictionary<string, int> orderedIndexById, Dictionary<string, WorkflowStep> stepById)
        {
            List<string>[] prerequisiteLists = new List<string>[orderedIds.Length];
            List<string>[] dependentLists = new List<string>[orderedIds.Length];
            for (int i = 0; i < orderedIds.Length; i++)
            {
                prerequisiteLists[i] = new List<string>();
                dependentLists[i] = new List<string>();
            }

            for (int i = 0; i < orderedIds.Length; i++)
            {
                WorkflowStep step = stepById[orderedIds[i]];
                foreach (string prerequisite in step.Prerequisites)
                {
                    int prerequisiteIndex = orderedIndexById[prerequisite];
                    prerequisiteLists[i].Add(prerequisite);
                    dependentLists[prerequisiteIndex].Add(step.Id);
                }
            }

            IReadOnlyList<string>[] prerequisiteViews = new IReadOnlyList<string>[orderedIds.Length];
            IReadOnlyList<string>[] dependentViews = new IReadOnlyList<string>[orderedIds.Length];
            for (int i = 0; i < orderedIds.Length; i++)
            {
                prerequisiteViews[i] = prerequisiteLists[i].AsReadOnly();
                dependentViews[i] = dependentLists[i].AsReadOnly();
            }

            return new WorkflowGraph(
                new ReadOnlyCollection<string>(orderedIds),
                prerequisiteViews,
                dependentViews,
                orderedIndexById);
        }

        private static StateMachineDefinition<StepStatus, StepEvent> BuildStepTransitions()
        {
            return new StateMachineBuilder<StepStatus, StepEvent>()
                .AddState(StepStatus.Pending, false)
                .AddState(StepStatus.Running, false)
                .AddState(StepStatus.Succeeded, true)
                .AddState(StepStatus.Failed, true)
                .AddState(StepStatus.Blocked, true)
                .AddTransition("start", StepStatus.Pending, StepEvent.Start, StepStatus.Running)
                .AddTransition("succeed", StepStatus.Running, StepEvent.Succeed, StepStatus.Succeeded)
                .AddTransition("fail", StepStatus.Running, StepEvent.Fail, StepStatus.Failed)
                .AddTransition("block", StepStatus.Pending, StepEvent.Block, StepStatus.Blocked)
                .Build();
        }

        private static void CollectEdges(
            List<WorkflowStep> uniqueSteps,
            Dictionary<string, int> declarationIndexById,
            List<WorkflowProblem> problems,
            List<int> edgeFrom,
            List<int> edgeTo)
        {
            for (int i = 0; i < uniqueSteps.Count; i++)
            {
                WorkflowStep step = uniqueSteps[i];
                foreach (string prerequisite in step.Prerequisites)
                {
                    int prerequisiteIndex;
                    if (!declarationIndexById.TryGetValue(prerequisite, out prerequisiteIndex))
                    {
                        problems.Add(new WorkflowProblem("unknown-prerequisite", new string[] { step.Id, prerequisite }));
                        continue;
                    }

                    edgeFrom.Add(prerequisiteIndex);
                    edgeTo.Add(i);
                }
            }
        }

        private static void CollectUniqueSteps(
            IEnumerable<WorkflowStep> steps,
            List<WorkflowStep> uniqueSteps,
            Dictionary<string, int> declarationIndexById,
            Dictionary<string, WorkflowStep> stepById,
            List<WorkflowProblem> problems)
        {
            foreach (WorkflowStep step in steps)
            {
                if (step == null)
                {
                    throw new ArgumentException("The step list cannot contain null.", nameof(steps));
                }

                if (declarationIndexById.ContainsKey(step.Id))
                {
                    problems.Add(new WorkflowProblem("duplicate-id", new string[] { step.Id }));
                    continue;
                }

                declarationIndexById.Add(step.Id, uniqueSteps.Count);
                stepById.Add(step.Id, step);
                uniqueSteps.Add(step);
            }
        }

        private static Dictionary<string, StepStatus> CopyStatuses(WorkflowSnapshot snapshot)
        {
            Dictionary<string, StepStatus> statuses = new Dictionary<string, StepStatus>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, StepStatus> pair in snapshot.Statuses)
            {
                statuses.Add(pair.Key, pair.Value);
            }

            return statuses;
        }

        private void RequirePrerequisitesMet(int stepIndex, string stepId, StepStatus currentStatus, StepEvent stepEvent, WorkflowSnapshot snapshot)
        {
            if (stepEvent != StepEvent.Start)
            {
                return;
            }

            IReadOnlyList<string> stepPrerequisites = prerequisites[stepIndex];
            for (int i = 0; i < stepPrerequisites.Count; i++)
            {
                if (snapshot.StatusOf(stepPrerequisites[i]) != StepStatus.Succeeded)
                {
                    throw new WorkflowTransitionException(stepId, currentStatus, stepEvent);
                }
            }
        }

        /// <summary>
        /// Checks that a snapshot is not null and has exactly this graph's step identifiers.
        /// </summary>
        /// <param name="snapshot">The snapshot to check.</param>
        /// <param name="parameterName">The parameter name, used in the error message.</param>
        /// <exception cref="ArgumentNullException"><paramref name="snapshot"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="snapshot"/> has different step identifiers from this graph.</exception>
        private void RequireSnapshot(WorkflowSnapshot snapshot, string parameterName)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(parameterName);
            }

            if (snapshot.Statuses.Count != stepIds.Count)
            {
                throw new ArgumentException("The snapshot has different step identifiers from this workflow.", parameterName);
            }

            for (int i = 0; i < stepIds.Count; i++)
            {
                if (!snapshot.Statuses.ContainsKey(stepIds[i]))
                {
                    throw new ArgumentException("The snapshot has different step identifiers from this workflow.", parameterName);
                }
            }
        }

        private int ResolveStepIndex(string stepId, StepEvent stepEvent)
        {
            if (stepId == null)
            {
                throw new ArgumentNullException(nameof(stepId));
            }

            if (string.IsNullOrWhiteSpace(stepId))
            {
                throw new ArgumentException("The step identifier needs text.", nameof(stepId));
            }

            int stepIndex;
            if (!indexById.TryGetValue(stepId, out stepIndex))
            {
                throw new ArgumentException("The workflow has no step with identifier '" + stepId + "'.", nameof(stepId));
            }

            if (stepEvent == StepEvent.Block)
            {
                throw new ArgumentException("Callers cannot apply the Block event.", nameof(stepEvent));
            }

            if (stepEvent != StepEvent.Start && stepEvent != StepEvent.Succeed && stepEvent != StepEvent.Fail)
            {
                throw new ArgumentException("The event is not Start, Succeed or Fail.", nameof(stepEvent));
            }

            return stepIndex;
        }
    }
}
