// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Agents.Terminal
{
    /// <summary>
    /// Thrown when a tmux command fails because the session (or its tmux server) no longer exists.
    /// </summary>
    public sealed class TmuxSessionGoneException : Exception
    {
        /// <summary>
        /// Creates the exception.
        /// </summary>
        /// <param name="sessionName">The tmux session that is gone.</param>
        /// <param name="stderr">The standard error text tmux printed.</param>
        public TmuxSessionGoneException(string sessionName, string stderr)
            : base($"tmux session '{sessionName}' is gone: {stderr.Trim()}")
        {
            SessionName = sessionName;
            Stderr = stderr;
        }

        /// <summary>
        /// The tmux session that is gone.
        /// </summary>
        public string SessionName { get; }

        /// <summary>
        /// The standard error text tmux printed.
        /// </summary>
        public string Stderr { get; }
    }
}
