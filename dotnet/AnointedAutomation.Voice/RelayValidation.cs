// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Voice
{
    internal static class RelayValidation
    {
        internal static void CheckLimits(bool invalid, string paramName)
        {
            if (invalid)
            {
                throw new ArgumentOutOfRangeException(paramName, "Limits must be positive.");
            }
        }

        internal static void CheckPort(int port, string paramName)
        {
            if (port < 0 || port > 65535)
            {
                throw new ArgumentOutOfRangeException(paramName);
            }
        }

        internal static void CheckTimeouts(TimeSpan preAuth, TimeSpan idle, TimeSpan write, string paramName, TimeSpan? queue = null)
        {
            if (preAuth <= TimeSpan.Zero || idle <= TimeSpan.Zero || write <= TimeSpan.Zero || queue <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(paramName, "Timeouts must be positive.");
            }
        }
    }
}
