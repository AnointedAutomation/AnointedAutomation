// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Caching.Tests
{
    /// <summary>
    /// A deterministic fake clock for tests. Time only moves when <see cref="Advance"/> is called, so expiration can be
    /// checked at the exact boundary without sleeping.
    /// </summary>
    internal sealed class ManualTimeProvider : TimeProvider
    {
        private DateTimeOffset _now;

        /// <summary>
        /// Creates the fake clock starting at the given time.
        /// </summary>
        /// <param name="start">The initial time returned by <see cref="GetUtcNow"/>.</param>
        public ManualTimeProvider(DateTimeOffset start)
        {
            _now = start;
        }

        /// <summary>
        /// Moves the clock forward by the given span.
        /// </summary>
        /// <param name="by">The span to advance.</param>
        public void Advance(TimeSpan by)
        {
            _now = _now.Add(by);
        }

        /// <summary>
        /// Gets the current fake time.
        /// </summary>
        /// <returns>The current fake time.</returns>
        public override DateTimeOffset GetUtcNow()
        {
            return _now;
        }
    }
}
