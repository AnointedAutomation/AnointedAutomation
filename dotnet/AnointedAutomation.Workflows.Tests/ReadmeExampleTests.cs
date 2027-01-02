// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Workflows;
using Xunit;

namespace AnointedAutomation.Workflows.Tests
{
    /// <summary>
    /// Proves the README quick-start example compiles and runs with the expected output.
    /// </summary>
    public class ReadmeExampleTests
    {

        private const string AaDuplicateLiteral1 = "fetch";
        /// <summary>
        /// Proves the exact README example produces the expected ready steps.
        /// </summary>
        [Fact]
        public void ReadmeExample_Compiles_AndRuns()
        {
            WorkflowGraph graph = WorkflowGraph.Create(new List<WorkflowStep>
            {
                new WorkflowStep(AaDuplicateLiteral1, Array.Empty<string>()),
                new WorkflowStep("parse", new string[] { AaDuplicateLiteral1 }),
                new WorkflowStep("save", new string[] { AaDuplicateLiteral1 })
            });

            WorkflowSnapshot snapshot = graph.CreateSnapshot();

            List<string> ready = new List<string>(graph.GetReadySteps(snapshot));
            Assert.Equal(new string[] { AaDuplicateLiteral1 }, ready);

            snapshot = graph.Apply(snapshot, AaDuplicateLiteral1, StepEvent.Start);
            snapshot = graph.Apply(snapshot, AaDuplicateLiteral1, StepEvent.Succeed);

            ready = new List<string>(graph.GetReadySteps(snapshot));
            Assert.Equal(new string[] { "parse", "save" }, ready);
            Assert.False(graph.IsFinished(snapshot));
        }
    }
}
