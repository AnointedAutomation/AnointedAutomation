// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit.Bank
{
    /// <summary>
    /// A clock that always answers the same instant. Useful in tests and to reproduce a bank byte for byte.
    /// </summary>
    public sealed class FixedGrantClock : IGrantClock
    {
        private readonly DateTimeOffset _utcNow;

        /// <summary>Creates a clock fixed to one instant.</summary>
        /// <param name="utcNow">The instant the clock always answers. Its offset must be zero.</param>
        /// <exception cref="ArgumentException">The offset of <paramref name="utcNow"/> is not zero.</exception>
        public FixedGrantClock(DateTimeOffset utcNow)
        {
            if (utcNow.Offset != TimeSpan.Zero)
            {
                throw new ArgumentException(
                    "The fixed clock instant must use a zero offset, not " + utcNow.Offset.ToString() + ".",
                    nameof(utcNow));
            }
            _utcNow = utcNow;
        }

        /// <summary>The instant the clock was created with.</summary>
        public DateTimeOffset utcNow { get { return _utcNow; } }
    }
}
