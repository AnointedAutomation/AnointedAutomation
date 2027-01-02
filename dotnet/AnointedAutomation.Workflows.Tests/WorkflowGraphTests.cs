// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Workflows;
using Xunit;

namespace AnointedAutomation.Workflows.Tests
{
    /// <summary>
    /// Unit tests for WorkflowGraph: ready steps, definition validation, transitions, blocking and snapshots.
    /// </summary>
    public class WorkflowGraphTests
    {

        private const string AaDuplicateLiteral1 = "missing";

        /// <summary>
        /// Proves that callers cannot apply the internal Block event directly.
        /// </summary>
        [Fact]
        public void Apply_BlockFromCaller_ThrowsArgumentException()
        {
            WorkflowGraph graph = WorkflowGraph.Create(new List<WorkflowStep>
            {
                new WorkflowStep("A", Array.Empty<string>())
            });
            WorkflowSnapshot snapshot = graph.CreateSnapshot();

            Assert.Throws<ArgumentException>(() => graph.Apply(snapshot, "A", StepEvent.Block));
            Assert.Equal(StepStatus.Pending, snapshot.StatusOf("A"));
        }

        /// <summary>
        /// Proves that Apply returns a new snapshot and leaves the input snapshot unchanged.
        /// </summary>
        [Fact]
        public void Apply_DoesNotMutateInputSnapshot()
        {
            WorkflowGraph graph = WorkflowGraph.Create(new List<WorkflowStep>
            {
                new WorkflowStep("A", Array.Empty<string>())
            });
            WorkflowSnapshot before = graph.CreateSnapshot();

            WorkflowSnapshot after = graph.Apply(before, "A", StepEvent.Start);

            Assert.NotSame(before, after);
            Assert.Equal(StepStatus.Pending, before.StatusOf("A"));
            Assert.Equal(StepStatus.Running, after.StatusOf("A"));
        }

        /// <summary>
        /// Proves that failing A blocks dependent B while independent C stays Pending and ready.
        /// </summary>
        [Fact]
        public void Apply_FailedPrerequisite_BlocksDependentsKeepsIndependentBranch()
        {
            WorkflowGraph graph = WorkflowGraph.Create(new List<WorkflowStep>
            {
                new WorkflowStep("A", Array.Empty<string>()),
                new WorkflowStep("B", new string[] { "A" }),
                new WorkflowStep("C", Array.Empty<string>())
            });
            WorkflowSnapshot snapshot = graph.CreateSnapshot();

            snapshot = graph.Apply(snapshot, "A", StepEvent.Start);
            snapshot = graph.Apply(snapshot, "A", StepEvent.Fail);

            Assert.Equal(StepStatus.Failed, snapshot.StatusOf("A"));
            Assert.Equal(StepStatus.Blocked, snapshot.StatusOf("B"));
            Assert.Equal(StepStatus.Pending, snapshot.StatusOf("C"));
            Assert.Equal(new string[] { "C" }, graph.GetReadySteps(snapshot));
        }

        /// <summary>
        /// Proves that failing a step blocks every transitive Pending dependent in the same Apply call.
        /// </summary>
        [Fact]
        public void Apply_Fail_BlocksTransitiveDependents()
        {
            WorkflowGraph graph = WorkflowGraph.Create(new List<WorkflowStep>
            {
                new WorkflowStep("A", Array.Empty<string>()),
                new WorkflowStep("B", new string[] { "A" }),
                new WorkflowStep("C", new string[] { "B" }),
                new WorkflowStep("D", Array.Empty<string>())
            });
            WorkflowSnapshot snapshot = graph.CreateSnapshot();

            snapshot = graph.Apply(snapshot, "A", StepEvent.Start);
            snapshot = graph.Apply(snapshot, "A", StepEvent.Fail);

            Assert.Equal(StepStatus.Failed, snapshot.StatusOf("A"));
            Assert.Equal(StepStatus.Blocked, snapshot.StatusOf("B"));
            Assert.Equal(StepStatus.Blocked, snapshot.StatusOf("C"));
            Assert.Equal(StepStatus.Pending, snapshot.StatusOf("D"));
            Assert.Equal(new string[] { "D" }, graph.GetReadySteps(snapshot));
            Assert.False(graph.IsFinished(snapshot));
        }

        /// <summary>
        /// Proves that a snapshot from a different graph is rejected by Apply.
        /// </summary>
        [Fact]
        public void Apply_SnapshotFromDifferentGraph_ThrowsArgumentException()
        {
            WorkflowGraph graph = WorkflowGraph.Create(new List<WorkflowStep>
            {
                new WorkflowStep("A", Array.Empty<string>())
            });
            WorkflowGraph other = WorkflowGraph.Create(new List<WorkflowStep>
            {
                new WorkflowStep("X", Array.Empty<string>())
            });

            Assert.Throws<ArgumentException>(() => graph.Apply(other.CreateSnapshot(), "A", StepEvent.Start));
        }

        /// <summary>
        /// Proves that starting a step before its prerequisite succeeds throws WorkflowTransitionException with the step id, status and event.
        /// </summary>
        [Fact]
        public void Apply_StartNotReadyStep_ThrowsTransitionException()
        {
            WorkflowGraph graph = WorkflowGraph.Create(new List<WorkflowStep>
            {
                new WorkflowStep("A", Array.Empty<string>()),
                new WorkflowStep("B", new string[] { "A" })
            });
            WorkflowSnapshot snapshot = graph.CreateSnapshot();

            WorkflowTransitionException exception = Assert.Throws<WorkflowTransitionException>(
                () => graph.Apply(snapshot, "B", StepEvent.Start));

            Assert.Equal("B", exception.StepId);
            Assert.Equal(StepStatus.Pending, exception.CurrentStatus);
            Assert.Equal(StepEvent.Start, exception.StepEvent);
        }

        /// <summary>
        /// Proves that starting a Running step is refused with WorkflowTransitionException.
        /// </summary>
        [Fact]
        public void Apply_StartRunningStep_ThrowsTransitionException()
        {
            WorkflowGraph graph = WorkflowGraph.Create(new List<WorkflowStep>
            {
                new WorkflowStep("A", Array.Empty<string>())
            });
            WorkflowSnapshot snapshot = graph.Apply(graph.CreateSnapshot(), "A", StepEvent.Start);

            WorkflowTransitionException exception = Assert.Throws<WorkflowTransitionException>(
                () => graph.Apply(snapshot, "A", StepEvent.Start));

            Assert.Equal("A", exception.StepId);
            Assert.Equal(StepStatus.Running, exception.CurrentStatus);
            Assert.Equal(StepEvent.Start, exception.StepEvent);
        }

        /// <summary>
        /// Proves that succeeding a Pending step throws WorkflowTransitionException with the step id, status and event.
        /// </summary>
        [Fact]
        public void Apply_SucceedPendingStep_ThrowsTransitionException()
        {
            WorkflowGraph graph = WorkflowGraph.Create(new List<WorkflowStep>
            {
                new WorkflowStep("A", Array.Empty<string>())
            });
            WorkflowSnapshot snapshot = graph.CreateSnapshot();

            WorkflowTransitionException exception = Assert.Throws<WorkflowTransitionException>(
                () => graph.Apply(snapshot, "A", StepEvent.Succeed));

            Assert.Equal("A", exception.StepId);
            Assert.Equal(StepStatus.Pending, exception.CurrentStatus);
            Assert.Equal(StepEvent.Succeed, exception.StepEvent);
        }

        /// <summary>
        /// Proves that a cycle is rejected and the problem names both cycle step identifiers.
        /// </summary>
        [Fact]
        public void Create_Cycle_ThrowsWithCycleIds()
        {
            WorkflowDefinitionException exception = Assert.Throws<WorkflowDefinitionException>(
                () => WorkflowGraph.Create(new List<WorkflowStep>
                {
                    new WorkflowStep("A", new string[] { "B" }),
                    new WorkflowStep("B", new string[] { "A" })
                }));

            WorkflowProblem problem = Assert.Single(exception.Problems);
            Assert.Equal("cycle", problem.Code);
            Assert.Contains("A", problem.StepIds);
            Assert.Contains("B", problem.StepIds);
            Assert.Equal(2, problem.StepIds.Count);
            Assert.Contains("A", exception.Message);
            Assert.Contains("B", exception.Message);
        }

        /// <summary>
        /// Proves that two steps with the same identifier are rejected with a duplicate-id problem naming the identifier.
        /// </summary>
        [Fact]
        public void Create_DuplicateId_Throws()
        {
            WorkflowDefinitionException exception = Assert.Throws<WorkflowDefinitionException>(
                () => WorkflowGraph.Create(new List<WorkflowStep>
                {
                    new WorkflowStep("A", Array.Empty<string>()),
                    new WorkflowStep("A", Array.Empty<string>())
                }));

            WorkflowProblem problem = Assert.Single(exception.Problems);
            Assert.Equal("duplicate-id", problem.Code);
            Assert.Equal(new string[] { "A" }, problem.StepIds);
        }

        /// <summary>
        /// Proves that Create reports duplicate, unknown prerequisite and cycle problems together in one exception.
        /// </summary>
        [Fact]
        public void Create_SeveralProblems_ReportsAllInOneException()
        {
            WorkflowDefinitionException exception = Assert.Throws<WorkflowDefinitionException>(
                () => WorkflowGraph.Create(new List<WorkflowStep>
                {
                    new WorkflowStep("A", Array.Empty<string>()),
                    new WorkflowStep("A", Array.Empty<string>()),
                    new WorkflowStep("B", new string[] { AaDuplicateLiteral1 }),
                    new WorkflowStep("C", new string[] { "D" }),
                    new WorkflowStep("D", new string[] { "C" })
                }));

            Assert.Equal(3, exception.Problems.Count);
            Assert.Contains(exception.Problems, problem => string.Equals(problem.Code, "duplicate-id", StringComparison.Ordinal));
            Assert.Contains(exception.Problems, problem => string.Equals(problem.Code, "unknown-prerequisite", StringComparison.Ordinal));
            Assert.Contains(exception.Problems, problem => string.Equals(problem.Code, "cycle", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves that a prerequisite that is not defined is rejected and the problem names the step and the prerequisite.
        /// </summary>
        [Fact]
        public void Create_UnknownPrerequisite_ThrowsWithStepAndPrerequisite()
        {
            WorkflowDefinitionException exception = Assert.Throws<WorkflowDefinitionException>(
                () => WorkflowGraph.Create(new List<WorkflowStep>
                {
                    new WorkflowStep("A", new string[] { AaDuplicateLiteral1 })
                }));

            WorkflowProblem problem = Assert.Single(exception.Problems);
            Assert.Equal("unknown-prerequisite", problem.Code);
            Assert.Contains("A", problem.StepIds);
            Assert.Contains(AaDuplicateLiteral1, problem.StepIds);
            Assert.Equal(2, problem.StepIds.Count);
        }
        /// <summary>
        /// Proves that with A -> B and A -> C, only A is ready first and B and C become ready together after A succeeds.
        /// </summary>
        [Fact]
        public void GetReadySteps_FanOut_OnlyRootReadyThenBothChildren()
        {
            WorkflowGraph graph = WorkflowGraph.Create(new List<WorkflowStep>
            {
                new WorkflowStep("A", Array.Empty<string>()),
                new WorkflowStep("B", new string[] { "A" }),
                new WorkflowStep("C", new string[] { "A" })
            });
            WorkflowSnapshot snapshot = graph.CreateSnapshot();

            Assert.Equal(new string[] { "A" }, graph.GetReadySteps(snapshot));

            snapshot = graph.Apply(snapshot, "A", StepEvent.Start);
            Assert.Empty(graph.GetReadySteps(snapshot));

            snapshot = graph.Apply(snapshot, "A", StepEvent.Succeed);
            Assert.Equal(new string[] { "B", "C" }, graph.GetReadySteps(snapshot));
        }

        /// <summary>
        /// Proves that IsFinished is true once every step is terminal and false while any step remains Pending or Running.
        /// </summary>
        [Fact]
        public void IsFinished_AllTerminal_ReturnsTrue()
        {
            WorkflowGraph graph = WorkflowGraph.Create(new List<WorkflowStep>
            {
                new WorkflowStep("A", Array.Empty<string>()),
                new WorkflowStep("B", new string[] { "A" })
            });
            WorkflowSnapshot snapshot = graph.CreateSnapshot();
            Assert.False(graph.IsFinished(snapshot));

            snapshot = graph.Apply(snapshot, "A", StepEvent.Start);
            snapshot = graph.Apply(snapshot, "A", StepEvent.Succeed);
            Assert.False(graph.IsFinished(snapshot));

            snapshot = graph.Apply(snapshot, "B", StepEvent.Start);
            snapshot = graph.Apply(snapshot, "B", StepEvent.Succeed);
            Assert.True(graph.IsFinished(snapshot));
        }

        /// <summary>
        /// Proves that StatusOf rejects an identifier that is not in the snapshot.
        /// </summary>
        [Fact]
        public void WorkflowSnapshot_StatusOfUnknown_ThrowsArgumentException()
        {
            WorkflowGraph graph = WorkflowGraph.Create(new List<WorkflowStep>
            {
                new WorkflowStep("A", Array.Empty<string>())
            });
            WorkflowSnapshot snapshot = graph.CreateSnapshot();

            Assert.Throws<ArgumentException>(() => snapshot.StatusOf(AaDuplicateLiteral1));
        }

        /// <summary>
        /// Proves that WorkflowStep rejects an empty identifier and a null prerequisites list.
        /// </summary>
        [Fact]
        public void WorkflowStep_InvalidArguments_Throw()
        {
            Assert.Throws<ArgumentException>(() => new WorkflowStep(" ", Array.Empty<string>()));
            Assert.Throws<ArgumentNullException>(() => new WorkflowStep("A", null!));
        }
    }
}
