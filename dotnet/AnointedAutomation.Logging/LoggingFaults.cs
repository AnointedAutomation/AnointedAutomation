// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Optimization.Logging
{
    /// <summary>
    /// Reports a failure that happens inside the logging pipeline itself, such as a subscriber that throws or a property
    /// whose ToString throws. The failure is written to the log as a Warning with the full exception, so it reaches the
    /// same subscribers (log store, alerts) as every other failure. A failure while a failure is already being reported
    /// on the same thread cannot be written to the log without recursing, so only that nested one is written to
    /// <see cref="Console.Error"/> as the last resort.
    /// </summary>
    internal static class LoggingFaults
    {
        /// <summary>
        /// True while this thread is writing a pipeline failure to the log.
        /// </summary>
        [ThreadStatic]
        private static bool _reporting;

        /// <summary>
        /// True for process-corrupting exceptions that a logging pipeline cannot meaningfully recover from, so they
        /// should be allowed to propagate rather than be swallowed.
        /// </summary>
        /// <param name="ex">The exception to classify.</param>
        /// <returns>True for a process-corrupting exception.</returns>
        internal static bool IsFatal(Exception ex)
        {
            return ex.GetType() == typeof(OutOfMemoryException)
                || ex.GetType() == typeof(StackOverflowException);
        }

        /// <summary>
        /// Writes a pipeline failure to the log at Warning with the full exception, or to <see cref="Console.Error"/> when
        /// this thread is already reporting one. Never throws.
        /// </summary>
        /// <param name="message">What failed, with the names that identify it. Never a secret or a message payload.</param>
        /// <param name="exception">The exception, written in full.</param>
        internal static void LogFailure(string message, Exception exception)
        {
            if (_reporting)
            {
                // Last-resort write, kept on purpose: the failure happened while another one was being logged, so logging
                // it through LogMessage again would raise the same subscribers and could recurse without end.
                Console.Error.WriteLine($"[AnointedAutomation.Logging] {message}: {exception}");
                return;
            }

            _reporting = true;
            try
            {
                LogMessage.Warning($"[AnointedAutomation.Logging] {message}", exception);
            }
            finally
            {
                _reporting = false;
            }
        }
    }
}
