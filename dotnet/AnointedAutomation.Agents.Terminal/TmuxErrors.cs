// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Agents.Terminal
{
    /// <summary>
    /// Reads tmux error text, so a caller can tell a session that is gone from a command that failed for another reason.
    /// </summary>
    public static class TmuxErrors
    {
        private static readonly string[] SessionGoneMarkers =
        {
            "can't find pane",
            "can't find session",
            "can't find window",
            "no server running",
            "session not found"
        };

        /// <summary>
        /// Tells whether tmux stderr says the session, window, pane or the whole server no longer exists.
        /// </summary>
        /// <param name="stderr">The standard error text of a failed tmux command.</param>
        /// <returns>True when the text holds one of the known "gone" messages (compared without regard to case).</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="stderr"/> is null.</exception>
        public static bool IsSessionGone(string stderr)
        {
            if (stderr == null)
            {
                throw new ArgumentNullException(nameof(stderr));
            }

            string lowered = stderr.ToLowerInvariant();
            foreach (string marker in SessionGoneMarkers)
            {
                if (lowered.Contains(marker, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
