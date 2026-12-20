// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.StateMachines
{
    /// <summary>
    /// The explicit result of firing one trigger: the state before, the state after, the trigger and the outcome.
    /// The library never stores or advances state itself.
    /// </summary>
    /// <typeparam name="TState">The caller's state type.</typeparam>
    /// <typeparam name="TTrigger">The caller's trigger type.</typeparam>
    public sealed class TransitionResult<TState, TTrigger>
        where TState : notnull
        where TTrigger : notnull
    {
        /// <summary>
        /// Creates a result for one fired trigger.
        /// </summary>
        /// <param name="previousState">The state supplied to <see cref="StateMachineDefinition{TState, TTrigger}.Fire"/>.</param>
        /// <param name="resultingState">The state after the trigger; equal to <paramref name="previousState"/> when the state is unchanged.</param>
        /// <param name="trigger">The trigger that was fired.</param>
        /// <param name="outcome">What happened.</param>
        /// <param name="transitionId">The id of the matched transition, or null when no transition matched.</param>
        /// <param name="guardException">The exception a guard threw, or null when no guard threw.</param>
        /// <exception cref="ArgumentNullException"><paramref name="previousState"/>, <paramref name="resultingState"/> or <paramref name="trigger"/> is null.</exception>
        public TransitionResult(
            TState previousState,
            TState resultingState,
            TTrigger trigger,
            TransitionOutcome outcome,
            string? transitionId,
            Exception? guardException)
        {
            ArgumentNullException.ThrowIfNull(previousState);
            ArgumentNullException.ThrowIfNull(resultingState);
            ArgumentNullException.ThrowIfNull(trigger);

            PreviousState = previousState;
            ResultingState = resultingState;
            Trigger = trigger;
            Outcome = outcome;
            TransitionId = transitionId;
            GuardException = guardException;
        }

        /// <summary>
        /// The exception a guard threw, or null when no guard threw.
        /// </summary>
        public Exception? GuardException { get; }

        /// <summary>
        /// What happened.
        /// </summary>
        public TransitionOutcome Outcome { get; }

        /// <summary>
        /// The state supplied to <see cref="StateMachineDefinition{TState, TTrigger}.Fire"/>.
        /// </summary>
        public TState PreviousState { get; }

        /// <summary>
        /// The state after the trigger; equal to <see cref="PreviousState"/> when the state is unchanged.
        /// </summary>
        public TState ResultingState { get; }

        /// <summary>
        /// The id of the matched transition, or null when no transition matched.
        /// </summary>
        public string? TransitionId { get; }

        /// <summary>
        /// The trigger that was fired.
        /// </summary>
        public TTrigger Trigger { get; }
    }
}
