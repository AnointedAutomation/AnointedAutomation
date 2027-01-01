// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation
{
    /// <summary>Only recover ordinary failures at callback boundaries.</summary>
    internal static class ExceptionPolicy
    {
        /// <summary>Says whether a caught exception may be handled, or is a process-level failure that must propagate.</summary>
        /// <param name="error">The caught exception.</param>
        /// <returns>False for out of memory, stack overflow and access violation; otherwise true.</returns>
        internal static bool CanRecover(Exception error)
        {
            return !typeof(OutOfMemoryException).IsAssignableFrom(error.GetType())
                && !typeof(StackOverflowException).IsAssignableFrom(error.GetType())
                && !typeof(AccessViolationException).IsAssignableFrom(error.GetType());
        }
    }
}
