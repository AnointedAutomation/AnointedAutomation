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
        /// <summary>
        /// Proves the exact README example produces the expected ready steps.
        /// </summary>
        [Fact]
        public void ReadmeExample_Compiles_AndRuns()
        {
            WorkflowGraph graph = WorkflowGraph.Create(new List<WorkflowStep>
            {
                new WorkflowStep("fetch", Array.Empty<string>()),
                new WorkflowStep("parse", new string[] { "fetch" }),
                new WorkflowStep("save", new string[] { "fetch" })
            });

            WorkflowSnapshot snapshot = graph.CreateSnapshot();

            List<string> ready = new List<string>(graph.GetReadySteps(snapshot));
            Assert.Equal(new string[] { "fetch" }, ready);

            snapshot = graph.Apply(snapshot, "fetch", StepEvent.Start);
            snapshot = graph.Apply(snapshot, "fetch", StepEvent.Succeed);

            ready = new List<string>(graph.GetReadySteps(snapshot));
            Assert.Equal(new string[] { "parse", "save" }, ready);
            Assert.False(graph.IsFinished(snapshot));
        }
    }
}
