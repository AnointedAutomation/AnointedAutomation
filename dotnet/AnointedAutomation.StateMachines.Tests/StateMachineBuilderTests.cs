// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

using static AnointedAutomation.StateMachines.Tests.MachineFixtures;

namespace AnointedAutomation.StateMachines.Tests
{
    /// <summary>
    /// Proves <see cref="StateMachineBuilder{TState, TTrigger}.Build"/> rejects invalid definitions with every
    /// problem collected in one exception.
    /// </summary>
    public class StateMachineBuilderTests
    {

        private const string AaDuplicateLiteral1 = "unlock";

        /// <summary>
        /// Proves an empty transition id is refused at the public boundary with <see cref="ArgumentException"/>.
        /// </summary>
        [Fact]
        public void AddTransition_EmptyId_ThrowsArgumentException()
        {
            StateMachineBuilder<State, Trigger> builder = new StateMachineBuilder<State, Trigger>()
                .AddState(State.Closed, false)
                .AddState(State.Open, false);

            Assert.Throws<ArgumentException>(() => builder.AddTransition(" ", State.Closed, Trigger.Open, State.Open));
        }

        /// <summary>
        /// Proves a repeated state is rejected as <c>duplicate-state</c>.
        /// </summary>
        [Fact]
        public void Build_DuplicateState_ThrowsDuplicateState()
        {
            StateMachineBuilder<State, Trigger> builder = new StateMachineBuilder<State, Trigger>()
                .AddState(State.Closed, false)
                .AddState(State.Closed, false);

            StateMachineDefinitionException exception = Assert.Throws<StateMachineDefinitionException>(() => builder.Build());

            DefinitionProblem problem = Assert.Single(exception.Problems);
            Assert.Equal("duplicate-state", problem.Code);
        }

        /// <summary>
        /// Proves a repeated transition id is rejected as <c>duplicate-transition-id</c>.
        /// </summary>
        [Fact]
        public void Build_DuplicateTransitionId_ThrowsDuplicateTransitionId()
        {
            StateMachineBuilder<State, Trigger> builder = new StateMachineBuilder<State, Trigger>()
                .AddState(State.Closed, false)
                .AddState(State.Open, false)
                .AddTransition("move", State.Closed, Trigger.Open, State.Open)
                .AddTransition("move", State.Open, Trigger.Close, State.Closed);

            StateMachineDefinitionException exception = Assert.Throws<StateMachineDefinitionException>(() => builder.Build());

            DefinitionProblem problem = Assert.Single(exception.Problems);
            Assert.Equal("duplicate-transition-id", problem.Code);
            Assert.Equal("move", problem.TransitionId);
        }

        /// <summary>
        /// Proves a definition with no states is rejected as <c>no-states</c>.
        /// </summary>
        [Fact]
        public void Build_NoStates_ThrowsNoStates()
        {
            StateMachineBuilder<State, Trigger> builder = new StateMachineBuilder<State, Trigger>();

            StateMachineDefinitionException exception = Assert.Throws<StateMachineDefinitionException>(() => builder.Build());

            DefinitionProblem problem = Assert.Single(exception.Problems);
            Assert.Equal("no-states", problem.Code);
        }

        /// <summary>
        /// Proves <c>Build</c> collects every problem in one pass and reports all of them in one exception.
        /// </summary>
        [Fact]
        public void Build_SeveralProblems_ReportsAllInOneException()
        {
            StateMachineBuilder<State, Trigger> builder = new StateMachineBuilder<State, Trigger>()
                .AddState(State.Closed, false)
                .AddState(State.Closed, false)
                .AddState(State.Locked, true)
                .AddTransition("open", State.Closed, Trigger.Open, State.Open)
                .AddTransition(AaDuplicateLiteral1, State.Locked, Trigger.Unlock, State.Closed);

            StateMachineDefinitionException exception = Assert.Throws<StateMachineDefinitionException>(() => builder.Build());

            Assert.Equal(3, exception.Problems.Count);
            List<string> codes = exception.Problems.Select(problem => problem.Code).ToList();
            Assert.Contains("duplicate-state", codes);
            Assert.Contains("unknown-target", codes);
            Assert.Contains("terminal-source", codes);
        }

        /// <summary>
        /// Proves a transition that leaves a terminal state is rejected as <c>terminal-source</c>.
        /// </summary>
        [Fact]
        public void Build_TransitionFromTerminal_ThrowsTerminalSource()
        {
            StateMachineBuilder<State, Trigger> builder = new StateMachineBuilder<State, Trigger>()
                .AddState(State.Closed, false)
                .AddState(State.Locked, true)
                .AddTransition(AaDuplicateLiteral1, State.Locked, Trigger.Unlock, State.Closed);

            StateMachineDefinitionException exception = Assert.Throws<StateMachineDefinitionException>(() => builder.Build());

            DefinitionProblem problem = Assert.Single(exception.Problems);
            Assert.Equal("terminal-source", problem.Code);
            Assert.Equal(AaDuplicateLiteral1, problem.TransitionId);
        }

        /// <summary>
        /// Proves two transitions with the same source state and trigger, one guarded and one not, are rejected as
        /// <c>ambiguous-transition</c>.
        /// </summary>
        [Fact]
        public void Build_TwoTransitionsSameSourceAndTrigger_ThrowsAmbiguous()
        {
            StateMachineBuilder<State, Trigger> builder = new StateMachineBuilder<State, Trigger>()
                .AddState(State.Closed, false)
                .AddState(State.Open, false)
                .AddTransition("open-guarded", State.Closed, Trigger.Open, State.Open, (state, trigger) => true)
                .AddTransition("open-plain", State.Closed, Trigger.Open, State.Open);

            StateMachineDefinitionException exception = Assert.Throws<StateMachineDefinitionException>(() => builder.Build());

            Assert.Contains(exception.Problems, problem => string.Equals(problem.Code, "ambiguous-transition", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves a transition from a state that was never added is rejected as <c>unknown-source</c>.
        /// </summary>
        [Fact]
        public void Build_UnknownSource_ThrowsUnknownSource()
        {
            StateMachineBuilder<State, Trigger> builder = new StateMachineBuilder<State, Trigger>()
                .AddState(State.Open, false)
                .AddTransition("open", State.Closed, Trigger.Open, State.Open);

            StateMachineDefinitionException exception = Assert.Throws<StateMachineDefinitionException>(() => builder.Build());

            DefinitionProblem problem = Assert.Single(exception.Problems);
            Assert.Equal("unknown-source", problem.Code);
            Assert.Equal("open", problem.TransitionId);
        }

        /// <summary>
        /// Proves a transition to a state that was never added is rejected with one <c>unknown-target</c> problem
        /// that names the transition id.
        /// </summary>
        [Fact]
        public void Build_UnknownTarget_ThrowsWithUnknownTargetCode()
        {
            StateMachineBuilder<State, Trigger> builder = new StateMachineBuilder<State, Trigger>()
                .AddState(State.Closed, false)
                .AddTransition("open", State.Closed, Trigger.Open, State.Open);

            StateMachineDefinitionException exception = Assert.Throws<StateMachineDefinitionException>(() => builder.Build());

            DefinitionProblem problem = Assert.Single(exception.Problems);
            Assert.Equal("unknown-target", problem.Code);
            Assert.Equal("open", problem.TransitionId);
        }

        private enum Trigger
        {
            Open,
            Close,
            Lock,
            Unlock
        }
    }
}
