// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Agents.Terminal
{
    /// <summary>
    /// Thrown when a tmux command exits non-zero for a reason other than a vanished session.
    /// </summary>
    public sealed class TmuxCommandException : Exception
    {
        /// <summary>
        /// Creates the exception.
        /// </summary>
        /// <param name="arguments">The arguments passed to tmux.</param>
        /// <param name="exitCode">The exit code tmux returned.</param>
        /// <param name="stderr">The standard error text tmux printed.</param>
        public TmuxCommandException(IReadOnlyList<string> arguments, int exitCode, string stderr)
            : base($"tmux {string.Join(' ', arguments)} exited with {exitCode}: {stderr.Trim()}")
        {
            Arguments = arguments;
            ExitCode = exitCode;
            Stderr = stderr;
        }

        /// <summary>
        /// The arguments passed to tmux.
        /// </summary>
        public IReadOnlyList<string> Arguments { get; }

        /// <summary>
        /// The exit code tmux returned.
        /// </summary>
        public int ExitCode { get; }

        /// <summary>
        /// The standard error text tmux printed.
        /// </summary>
        public string Stderr { get; }
    }
}
