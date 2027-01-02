// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Logging
{
    /// <summary>
    /// Event arguments for log message events.
    /// </summary>
    public class LogMessageEventArgs : System.EventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="LogMessageEventArgs"/> class.
        /// </summary>
        /// <param name="logMessage">The log message associated with this event; must not be null.</param>
        public LogMessageEventArgs(LogMessage logMessage)
        {
            if (logMessage == null)
            {
                throw new ArgumentNullException(nameof(logMessage));
            }
            Log = logMessage;
        }

        /// <summary>
        /// Gets the log message associated with this event.
        /// </summary>
        public LogMessage Log { get; }
    }
}

// Jesus is King ✝️