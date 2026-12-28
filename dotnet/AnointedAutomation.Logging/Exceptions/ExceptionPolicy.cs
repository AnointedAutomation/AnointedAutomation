// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation
{
    /// <summary>Only recover ordinary failures at callback boundaries.</summary>
    internal static class ExceptionPolicy
    {
        internal static bool CanRecover(Exception error)
        {
            return !typeof(OutOfMemoryException).IsAssignableFrom(error.GetType())
                && !typeof(StackOverflowException).IsAssignableFrom(error.GetType())
                && !typeof(AccessViolationException).IsAssignableFrom(error.GetType());
        }
    }
}
