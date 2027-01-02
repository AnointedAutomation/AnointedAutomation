// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

using static AnointedAutomation.StateMachines.Tests.MachineFixtures;

namespace AnointedAutomation.StateMachines.Tests
{
    /// <summary>
    /// Proves <see cref="StateMachineDefinition{TState, TTrigger}.Fire"/> returns the explicit result for every
    /// outcome and never advances state itself.
    /// </summary>
    public class StateMachineDefinitionTests
    {

        private const string AaDuplicateLiteral1 = "Closed";
        private const string AaDuplicateLiteral2 = "Locked";

        /// <summary>
        /// Proves a guard that returns false returns <c>GuardRejected</c> and keeps the state unchanged.
        /// </summary>
        [Fact]
        public void Fire_GuardFalse_ReturnsGuardRejectedAndSameState()
        {
            StateMachineDefinition<State, Trigger> door = new StateMachineBuilder<State, Trigger>()
                .AddState(State.Closed, false)
                .AddState(State.Open, false)
                .AddTransition("open", State.Closed, Trigger.Open, State.Open, (state, trigger) => false)
                .Build();

            TransitionResult<State, Trigger> result = door.Fire(State.Closed, Trigger.Open);

            Assert.Equal(TransitionOutcome.GuardRejected, result.Outcome);
            Assert.Equal(State.Closed, result.PreviousState);
            Assert.Equal(State.Closed, result.ResultingState);
            Assert.Equal("open", result.TransitionId);
            Assert.Null(result.GuardException);
        }

        /// <summary>
        /// Proves a guard that throws returns <c>GuardFailed</c> with the thrown exception attached and the state unchanged.
        /// </summary>
        [Fact]
        public void Fire_GuardThrows_ReturnsGuardFailedWithException()
        {
            InvalidOperationException thrown = new InvalidOperationException("guard failed");
            StateMachineDefinition<State, Trigger> door = new StateMachineBuilder<State, Trigger>()
                .AddState(State.Closed, false)
                .AddState(State.Open, false)
                .AddTransition("open", State.Closed, Trigger.Open, State.Open, (state, trigger) => throw thrown)
                .Build();

            TransitionResult<State, Trigger> result = door.Fire(State.Closed, Trigger.Open);

            Assert.Equal(TransitionOutcome.GuardFailed, result.Outcome);
            Assert.Equal(State.Closed, result.PreviousState);
            Assert.Equal(State.Closed, result.ResultingState);
            Assert.Equal("open", result.TransitionId);
            Assert.Same(thrown, result.GuardException);
        }

        /// <summary>
        /// Proves a trigger with no transition returns <c>Unhandled</c>, keeps the state and leaves the transition id null.
        /// </summary>
        [Fact]
        public void Fire_NoTransition_ReturnsUnhandledAndSameState()
        {
            StateMachineDefinition<State, Trigger> door = BuildDoor();

            TransitionResult<State, Trigger> result = door.Fire(State.Closed, Trigger.Close);

            Assert.Equal(TransitionOutcome.Unhandled, result.Outcome);
            Assert.Equal(State.Closed, result.PreviousState);
            Assert.Equal(State.Closed, result.ResultingState);
            Assert.Null(result.TransitionId);
            Assert.Null(result.GuardException);
        }

        /// <summary>
        /// Proves a self-transition returns <c>Accepted</c> with the resulting state equal to the previous state.
        /// </summary>
        [Fact]
        public void Fire_SelfTransition_ReturnsAcceptedSameState()
        {
            StateMachineDefinition<State, Trigger> door = new StateMachineBuilder<State, Trigger>()
                .AddState(State.Closed, false)
                .AddTransition("reset", State.Closed, Trigger.Reset, State.Closed)
                .Build();

            TransitionResult<State, Trigger> result = door.Fire(State.Closed, Trigger.Reset);

            Assert.Equal(TransitionOutcome.Accepted, result.Outcome);
            Assert.Equal(State.Closed, result.PreviousState);
            Assert.Equal(State.Closed, result.ResultingState);
            Assert.Equal("reset", result.TransitionId);
        }

        /// <summary>
        /// Proves firing any trigger in a terminal state returns <c>TerminalState</c> with the state unchanged.
        /// </summary>
        [Fact]
        public void Fire_TerminalState_ReturnsTerminalState()
        {
            StateMachineDefinition<State, Trigger> door = BuildDoor();

            TransitionResult<State, Trigger> result = door.Fire(State.Locked, Trigger.Open);

            Assert.Equal(TransitionOutcome.TerminalState, result.Outcome);
            Assert.Equal(State.Locked, result.PreviousState);
            Assert.Equal(State.Locked, result.ResultingState);
            Assert.Null(result.TransitionId);
            Assert.Null(result.GuardException);
        }

        /// <summary>
        /// Proves firing with a state that was never added throws <see cref="ArgumentException"/>.
        /// </summary>
        [Fact]
        public void Fire_UnknownCurrentState_ThrowsArgumentException()
        {
            StateMachineDefinition<State, Trigger> door = BuildDoor();

            Assert.Throws<ArgumentException>(() => door.Fire((State)99, Trigger.Open));
        }

        /// <summary>
        /// Proves a valid trigger returns <c>Accepted</c>, the target state, the previous state and the transition id.
        /// </summary>
        [Fact]
        public void Fire_ValidTrigger_ReturnsAcceptedAndTarget()
        {
            StateMachineDefinition<State, Trigger> door = BuildDoor();

            TransitionResult<State, Trigger> result = door.Fire(State.Closed, Trigger.Open);

            Assert.Equal(TransitionOutcome.Accepted, result.Outcome);
            Assert.Equal(State.Closed, result.PreviousState);
            Assert.Equal(State.Open, result.ResultingState);
            Assert.Equal(Trigger.Open, result.Trigger);
            Assert.Equal("open", result.TransitionId);
            Assert.Null(result.GuardException);
        }

        /// <summary>
        /// Proves the README quick-start example compiles as written and returns the documented outcomes.
        /// </summary>
        [Fact]
        public void ReadmeExample_Compiles_AndRuns()
        {
            bool keyInLock = true;

            StateMachineDefinition<string, string> door = new StateMachineBuilder<string, string>()
                .AddState(AaDuplicateLiteral1, false)
                .AddState("Open", false)
                .AddState(AaDuplicateLiteral2, true)
                .AddTransition("open", AaDuplicateLiteral1, "Open", "Open")
                .AddTransition("close", "Open", "Close", AaDuplicateLiteral1)
                .AddTransition("lock", AaDuplicateLiteral1, "Lock", AaDuplicateLiteral2, (state, trigger) => keyInLock)
                .Build();

            TransitionResult<string, string> opened = door.Fire(AaDuplicateLiteral1, "Open");
            Assert.Equal(TransitionOutcome.Accepted, opened.Outcome);
            Assert.Equal("Open", opened.ResultingState);

            TransitionResult<string, string> locked = door.Fire(AaDuplicateLiteral1, "Lock");
            Assert.Equal(TransitionOutcome.Accepted, locked.Outcome);
            Assert.Equal(AaDuplicateLiteral2, locked.ResultingState);

            TransitionResult<string, string> afterLock = door.Fire(AaDuplicateLiteral2, "Open");
            Assert.Equal(TransitionOutcome.TerminalState, afterLock.Outcome);
            Assert.Equal(AaDuplicateLiteral2, afterLock.ResultingState);
        }

        /// <summary>
        /// Proves <see cref="StateMachineDefinition{TState, TTrigger}.States"/> lists the added states in order and
        /// <see cref="StateMachineDefinition{TState, TTrigger}.IsTerminal"/> reports the terminal flag.
        /// </summary>
        [Fact]
        public void States_AndIsTerminal_ReportTheDefinition()
        {
            StateMachineDefinition<State, Trigger> door = BuildDoor();

            Assert.Equal(3, door.States.Count);
            Assert.Equal(State.Closed, door.States[0]);
            Assert.Equal(State.Open, door.States[1]);
            Assert.Equal(State.Locked, door.States[2]);
            Assert.False(door.IsTerminal(State.Closed));
            Assert.True(door.IsTerminal(State.Locked));
        }

        private static StateMachineDefinition<State, Trigger> BuildDoor()
        {
            return new StateMachineBuilder<State, Trigger>()
                .AddState(State.Closed, false)
                .AddState(State.Open, false)
                .AddState(State.Locked, true)
                .AddTransition("open", State.Closed, Trigger.Open, State.Open)
                .AddTransition("close", State.Open, Trigger.Close, State.Closed)
                .AddTransition("lock", State.Closed, Trigger.Lock, State.Locked)
                .Build();
        }

        private enum Trigger
        {
            Open,
            Close,
            Lock,
            Unlock,
            Reset
        }
    }
}
