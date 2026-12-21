// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.StateMachines
{
    /// <summary>
    /// The outcome of firing one trigger against a state machine definition.
    /// </summary>
    public enum TransitionOutcome
    {
        /// <summary>
        /// A transition matched and its guard passed (or it has no guard); the resulting state is the target.
        /// </summary>
        Accepted,

        /// <summary>
        /// No transition is defined for the source state and trigger; the state is unchanged.
        /// </summary>
        Unhandled,

        /// <summary>
        /// A transition matched but its guard returned false; the state is unchanged.
        /// </summary>
        GuardRejected,

        /// <summary>
        /// A transition matched but its guard threw; the exception is attached and the state is unchanged.
        /// </summary>
        GuardFailed,

        /// <summary>
        /// The current state is terminal; no transition is attempted and the state is unchanged.
        /// </summary>
        TerminalState
    }
}
