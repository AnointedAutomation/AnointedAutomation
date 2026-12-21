// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.StateMachines
{
    /// <summary>
    /// Collects states and transitions and builds an immutable <see cref="StateMachineDefinition{TState, TTrigger}"/>.
    /// A definition problem is reported by <see cref="Build"/> as a <see cref="StateMachineDefinitionException"/>
    /// that lists every problem found in one pass.
    /// </summary>
    /// <typeparam name="TState">The caller's state type, compared with <see cref="EqualityComparer{T}.Default"/>.</typeparam>
    /// <typeparam name="TTrigger">The caller's trigger type, compared with <see cref="EqualityComparer{T}.Default"/>.</typeparam>
    public sealed class StateMachineBuilder<TState, TTrigger>
        where TState : notnull
        where TTrigger : notnull
    {
        private readonly List<StateEntry> stateEntries = new List<StateEntry>();
        private readonly List<TransitionEntry> transitionEntries = new List<TransitionEntry>();

        /// <summary>
        /// Adds a state to the definition.
        /// </summary>
        /// <param name="state">The state to add.</param>
        /// <param name="isTerminal">True when no transition may leave this state.</param>
        /// <returns>This builder, so calls can be chained.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="state"/> is null.</exception>
        public StateMachineBuilder<TState, TTrigger> AddState(TState state, bool isTerminal)
        {
            ArgumentNullException.ThrowIfNull(state);

            stateEntries.Add(new StateEntry(state, isTerminal));
            return this;
        }

        /// <summary>
        /// Adds an unguarded transition from one state to another for one trigger.
        /// </summary>
        /// <param name="transitionId">The unique id of the transition; must not be empty or whitespace.</param>
        /// <param name="source">The state the transition starts from.</param>
        /// <param name="trigger">The trigger that fires the transition.</param>
        /// <param name="target">The state the transition moves to.</param>
        /// <returns>This builder, so calls can be chained.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="transitionId"/>, <paramref name="source"/>, <paramref name="trigger"/> or <paramref name="target"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="transitionId"/> is empty or whitespace.</exception>
        public StateMachineBuilder<TState, TTrigger> AddTransition(string transitionId, TState source, TTrigger trigger, TState target)
        {
            return AddTransitionCore(transitionId, source, trigger, target, null);
        }

        /// <summary>
        /// Adds a guarded transition from one state to another for one trigger. The guard receives the current state
        /// and the trigger; it returns true to accept the transition and false to reject it.
        /// </summary>
        /// <param name="transitionId">The unique id of the transition; must not be empty or whitespace.</param>
        /// <param name="source">The state the transition starts from.</param>
        /// <param name="trigger">The trigger that fires the transition.</param>
        /// <param name="target">The state the transition moves to.</param>
        /// <param name="guard">The guard that decides whether the transition is accepted.</param>
        /// <returns>This builder, so calls can be chained.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="transitionId"/>, <paramref name="source"/>, <paramref name="trigger"/>, <paramref name="target"/> or <paramref name="guard"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="transitionId"/> is empty or whitespace.</exception>
        public StateMachineBuilder<TState, TTrigger> AddTransition(string transitionId, TState source, TTrigger trigger, TState target, Func<TState, TTrigger, bool> guard)
        {
            ArgumentNullException.ThrowIfNull(guard);

            return AddTransitionCore(transitionId, source, trigger, target, guard);
        }

        /// <summary>
        /// Validates the definition and returns an immutable state machine definition. Every problem is collected in
        /// one pass; when any problem exists, a <see cref="StateMachineDefinitionException"/> is thrown whose message
        /// lists each problem code and transition id.
        /// </summary>
        /// <returns>The immutable definition.</returns>
        /// <exception cref="StateMachineDefinitionException">The definition has one or more problems.</exception>
        public StateMachineDefinition<TState, TTrigger> Build()
        {
            List<DefinitionProblem> problems = new List<DefinitionProblem>();
            HashSet<TState> states = new HashSet<TState>(EqualityComparer<TState>.Default);
            HashSet<TState> terminalStates = new HashSet<TState>(EqualityComparer<TState>.Default);
            List<TState> orderedStates = new List<TState>();

            CollectStates(states, terminalStates, orderedStates, problems);
            Dictionary<(TState, TTrigger), Transition<TState, TTrigger>> transitions = CollectTransitions(states, terminalStates, problems);

            if (problems.Count > 0)
            {
                throw new StateMachineDefinitionException(BuildMessage(problems), problems.AsReadOnly());
            }

            return new StateMachineDefinition<TState, TTrigger>(orderedStates.AsReadOnly(), states, terminalStates, transitions);
        }

        private StateMachineBuilder<TState, TTrigger> AddTransitionCore(
            string transitionId,
            TState source,
            TTrigger trigger,
            TState target,
            Func<TState, TTrigger, bool>? guard)
        {
            ArgumentNullException.ThrowIfNull(transitionId);
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(trigger);
            ArgumentNullException.ThrowIfNull(target);

            if (string.IsNullOrWhiteSpace(transitionId))
            {
                throw new ArgumentException("The transition id must not be empty or whitespace.", nameof(transitionId));
            }

            transitionEntries.Add(new TransitionEntry(transitionId, source, trigger, target, guard));
            return this;
        }

        private static string BuildMessage(List<DefinitionProblem> problems)
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("The state machine definition has ");
            builder.Append(problems.Count);
            builder.Append(problems.Count == 1 ? " problem: " : " problems: ");

            for (int i = 0; i < problems.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append("; ");
                }

                DefinitionProblem problem = problems[i];
                builder.Append(problem.Code);
                if (problem.TransitionId.Length > 0)
                {
                    builder.Append(" (transition '");
                    builder.Append(problem.TransitionId);
                    builder.Append("')");
                }

                builder.Append(": ");
                builder.Append(problem.Message);
            }

            return builder.ToString();
        }

        private void CollectStates(HashSet<TState> states, HashSet<TState> terminalStates, List<TState> orderedStates, List<DefinitionProblem> problems)
        {
            if (stateEntries.Count == 0)
            {
                problems.Add(new DefinitionProblem("no-states", string.Empty, "The state machine has no states."));
            }

            foreach (StateEntry entry in stateEntries)
            {
                if (!states.Add(entry.State))
                {
                    problems.Add(new DefinitionProblem(
                        "duplicate-state",
                        string.Empty,
                        "The state '" + entry.State.ToString() + "' was added more than once."));
                    continue;
                }

                orderedStates.Add(entry.State);
                if (entry.IsTerminal)
                {
                    terminalStates.Add(entry.State);
                }
            }
        }

        private Dictionary<(TState, TTrigger), Transition<TState, TTrigger>> CollectTransitions(HashSet<TState> states, HashSet<TState> terminalStates, List<DefinitionProblem> problems)
        {
            HashSet<string> transitionIds = new HashSet<string>(StringComparer.Ordinal);
            HashSet<(TState, TTrigger)> seenKeys = new HashSet<(TState, TTrigger)>();
            Dictionary<(TState, TTrigger), Transition<TState, TTrigger>> transitions = new Dictionary<(TState, TTrigger), Transition<TState, TTrigger>>();

            foreach (TransitionEntry entry in transitionEntries)
            {
                bool valid = true;

                if (!transitionIds.Add(entry.TransitionId))
                {
                    problems.Add(new DefinitionProblem(
                        "duplicate-transition-id",
                        entry.TransitionId,
                        "The transition id '" + entry.TransitionId + "' is used more than once."));
                    valid = false;
                }

                bool sourceKnown = states.Contains(entry.Source);
                if (!sourceKnown)
                {
                    problems.Add(new DefinitionProblem(
                        "unknown-source",
                        entry.TransitionId,
                        "The source state '" + entry.Source.ToString() + "' of transition '" + entry.TransitionId + "' was not added."));
                    valid = false;
                }

                if (!states.Contains(entry.Target))
                {
                    problems.Add(new DefinitionProblem(
                        "unknown-target",
                        entry.TransitionId,
                        "The target state '" + entry.Target.ToString() + "' of transition '" + entry.TransitionId + "' was not added."));
                    valid = false;
                }

                if (sourceKnown && terminalStates.Contains(entry.Source))
                {
                    problems.Add(new DefinitionProblem(
                        "terminal-source",
                        entry.TransitionId,
                        "The transition '" + entry.TransitionId + "' leaves the terminal state '" + entry.Source.ToString() + "'."));
                    valid = false;
                }

                (TState, TTrigger) key = (entry.Source, entry.Trigger);
                if (!seenKeys.Add(key))
                {
                    problems.Add(new DefinitionProblem(
                        "ambiguous-transition",
                        entry.TransitionId,
                        "The transition '" + entry.TransitionId + "' repeats the source state and trigger of an earlier transition."));
                    valid = false;
                }

                if (valid)
                {
                    transitions.Add(key, new Transition<TState, TTrigger>(entry.TransitionId, entry.Target, entry.Guard));
                }
            }

            return transitions;
        }

        private sealed class StateEntry
        {
            public StateEntry(TState state, bool isTerminal)
            {
                State = state;
                IsTerminal = isTerminal;
            }

            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public bool IsTerminal { get; }

            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public TState State { get; }
        }

        private sealed class TransitionEntry
        {
            public TransitionEntry(string transitionId, TState source, TTrigger trigger, TState target, Func<TState, TTrigger, bool>? guard)
            {
                TransitionId = transitionId;
                Source = source;
                Trigger = trigger;
                Target = target;
                Guard = guard;
            }

            [System.Text.Json.Serialization.JsonPropertyOrder(4)]
            public Func<TState, TTrigger, bool>? Guard { get; }

            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public TState Source { get; }

            [System.Text.Json.Serialization.JsonPropertyOrder(3)]
            public TState Target { get; }

            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public string TransitionId { get; }

            [System.Text.Json.Serialization.JsonPropertyOrder(2)]
            public TTrigger Trigger { get; }
        }
    }
}
