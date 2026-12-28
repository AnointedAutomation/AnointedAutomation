// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

#if NETFRAMEWORK
namespace AnointedAutomation.SSO.Owin
#else
namespace AnointedAutomation.SSO
#endif
{
    /// <summary>What Anointed Automation said about a session.</summary>
    public enum AnointedSessionOutcome
    {
        /// <summary>No answer (network error, timeout, non-200, bad JSON). Keep the session: the check fails open.</summary>
        Unknown = 0,

        /// <summary>The session may continue.</summary>
        Active = 1,

        /// <summary>Anointed Automation said the session has ended. End it.</summary>
        Ended = 2,
    }

    /// <summary>The result of a session status check.</summary>
    public class AnointedSessionCheck
    {
        /// <summary>Why the outcome is Unknown (for your logs); null otherwise.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? Error { get; private set; }

        /// <summary>The outcome.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public AnointedSessionOutcome Outcome { get; private set; }

        /// <summary>
        /// The provider's reason when it answered: <c>active</c>, <c>account_gone</c>, <c>account_banned</c>,
        /// <c>signin_off</c> or <c>app_disconnected</c>. Null when the outcome is Unknown or no reason was sent.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Reason { get; private set; }

        /// <summary>True only when Anointed Automation answered that the session has ended.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool ShouldEndSession
        {
            get { return Outcome == AnointedSessionOutcome.Ended; }
        }

        /// <summary>An active answer.</summary>
        /// <param name="reason">The provider's reason, if any.</param>
        /// <returns>An Active check.</returns>
        public static AnointedSessionCheck Active(string? reason)
        {
            return new AnointedSessionCheck { Outcome = AnointedSessionOutcome.Active, Reason = reason };
        }

        /// <summary>An ended answer.</summary>
        /// <param name="reason">The provider's reason, if any.</param>
        /// <returns>An Ended check.</returns>
        public static AnointedSessionCheck Ended(string? reason)
        {
            return new AnointedSessionCheck { Outcome = AnointedSessionOutcome.Ended, Reason = reason };
        }

        /// <summary>No answer; the caller keeps the session.</summary>
        /// <param name="error">Why there was no answer.</param>
        /// <returns>An Unknown check.</returns>
        public static AnointedSessionCheck Unknown(string error)
        {
            if (string.IsNullOrWhiteSpace(error))
            {
                throw new ArgumentException("An error description is required.", nameof(error));
            }
            return new AnointedSessionCheck { Outcome = AnointedSessionOutcome.Unknown, Error = error };
        }
    }
}
