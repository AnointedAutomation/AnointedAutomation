// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.ChangeTracking.Tests
{
    /// <summary>
    /// A clock the tests move by hand, so captured times are fixed and never read from the system clock.
    /// </summary>
    internal sealed class ManualTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow;

        /// <summary>
        /// Creates the clock at the given time.
        /// </summary>
        /// <param name="utcNow">The starting UTC time.</param>
        public ManualTimeProvider(DateTimeOffset utcNow)
        {
            _utcNow = utcNow;
        }

        /// <summary>
        /// Moves the clock forward by the given amount.
        /// </summary>
        /// <param name="delta">The time to add.</param>
        public void Advance(TimeSpan delta)
        {
            _utcNow = _utcNow.Add(delta);
        }

        /// <summary>
        /// Returns the current hand-set UTC time.
        /// </summary>
        /// <returns>The current UTC time.</returns>
        public override DateTimeOffset GetUtcNow()
        {
            return _utcNow;
        }
    }
}
