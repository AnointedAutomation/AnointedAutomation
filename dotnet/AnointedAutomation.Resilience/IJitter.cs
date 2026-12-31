// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Resilience
{
    /// <summary>
    /// Turns a retry delay into the delay the policy actually waits. The result must be in [0, delay].
    /// </summary>
    public interface IJitter
    {
        /// <summary>
        /// Applies jitter to a computed retry delay.
        /// </summary>
        /// <param name="delay">The computed retry delay. Must not be negative.</param>
        /// <returns>A wait in [0, <paramref name="delay"/>].</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="delay"/> is negative.</exception>
        TimeSpan Apply(TimeSpan delay);
    }
}
