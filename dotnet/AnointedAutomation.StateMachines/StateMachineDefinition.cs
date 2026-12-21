// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.StateMachines
{
    /// <summary>
    /// An immutable state machine definition built by <see cref="StateMachineBuilder{TState, TTrigger}"/>. The caller
    /// supplies the current state on every <see cref="Fire"/> call; the definition never stores or advances state.
    /// </summary>
    /// <typeparam name="TState">The caller's state type.</typeparam>
    /// <typeparam name="TTrigger">The caller's trigger type.</typeparam>
    public sealed class StateMachineDefinition<TState, TTrigger>
        where TState : notnull
        where TTrigger : notnull
    {
        private readonly HashSet<TState> states;
        private readonly HashSet<TState> terminalStates;
        private readonly Dictionary<(TState, TTrigger), Transition<TState, TTrigger>> transitions;

        internal StateMachineDefinition(
            IReadOnlyList<TState> orderedStates,
            HashSet<TState> states,
            HashSet<TState> terminalStates,
            Dictionary<(TState, TTrigger), Transition<TState, TTrigger>> transitions)
        {
            States = orderedStates;
            this.states = states;
            this.terminalStates = terminalStates;
            this.transitions = transitions;
        }

        /// <summary>
        /// The states added to the definition, in the order they were added.
        /// </summary>
        public IReadOnlyList<TState> States { get; }

        /// <summary>
        /// Evaluates one trigger against the supplied current state and returns the explicit result. The definition
        /// never stores or advances state: the caller keeps the resulting state when the outcome is
        /// <see cref="TransitionOutcome.Accepted"/>.
        /// </summary>
        /// <param name="current">The current state; must have been added to the definition.</param>
        /// <param name="trigger">The trigger to fire.</param>
        /// <returns>
        /// The previous state, the resulting state, the trigger, the outcome, the matched transition id (null when no
        /// transition matched) and the guard exception (null when no guard threw).
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="current"/> or <paramref name="trigger"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="current"/> was not added to the definition.</exception>
        public TransitionResult<TState, TTrigger> Fire(TState current, TTrigger trigger)
        {
            ArgumentNullException.ThrowIfNull(current);
            ArgumentNullException.ThrowIfNull(trigger);

            if (!states.Contains(current))
            {
                throw new ArgumentException(
                    "The state '" + current.ToString() + "' was not added to the state machine.",
                    nameof(current));
            }

            if (terminalStates.Contains(current))
            {
                return new TransitionResult<TState, TTrigger>(
                    current,
                    current,
                    trigger,
                    TransitionOutcome.TerminalState,
                    null,
                    null);
            }

            Transition<TState, TTrigger>? transition;
            if (!transitions.TryGetValue((current, trigger), out transition))
            {
                return new TransitionResult<TState, TTrigger>(
                    current,
                    current,
                    trigger,
                    TransitionOutcome.Unhandled,
                    null,
                    null);
            }

            if (transition.Guard != null)
            {
                try
                {
                    if (!transition.Guard(current, trigger))
                    {
                        return new TransitionResult<TState, TTrigger>(
                            current,
                            current,
                            trigger,
                            TransitionOutcome.GuardRejected,
                            transition.Id,
                            null);
                    }
                }
                catch (Exception ex) when (ExceptionPolicy.CanRecover(ex))
                {
                    LogMessage.Warning(
                        "StateMachineDefinition.Fire: the guard of a transition threw.",
                        ex,
                        ("transitionId", transition.Id),
                        ("state", current.ToString()),
                        ("trigger", trigger.ToString()));
                    return new TransitionResult<TState, TTrigger>(
                        current,
                        current,
                        trigger,
                        TransitionOutcome.GuardFailed,
                        transition.Id,
                        ex);
                }
            }

            return new TransitionResult<TState, TTrigger>(
                current,
                transition.Target,
                trigger,
                TransitionOutcome.Accepted,
                transition.Id,
                null);
        }

        /// <summary>
        /// Tells whether a state is terminal (no transition may leave it).
        /// </summary>
        /// <param name="state">A state that was added to the definition.</param>
        /// <returns>True when the state was added as terminal.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="state"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="state"/> was not added to the definition.</exception>
        public bool IsTerminal(TState state)
        {
            ArgumentNullException.ThrowIfNull(state);

            if (!states.Contains(state))
            {
                throw new ArgumentException(
                    "The state '" + state.ToString() + "' was not added to the state machine.",
                    nameof(state));
            }

            return terminalStates.Contains(state);
        }

    }

    internal sealed class Transition<TState, TTrigger>
        where TState : notnull
        where TTrigger : notnull
    {
        public Transition(string id, TState target, Func<TState, TTrigger, bool>? guard)
        {
            Id = id;
            Target = target;
            Guard = guard;
        }

        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public Func<TState, TTrigger, bool>? Guard { get; }

        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Id { get; }

        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public TState Target { get; }
    }
}
