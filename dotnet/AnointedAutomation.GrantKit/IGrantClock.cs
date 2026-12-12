// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit
{
    /// <summary>
    /// Supplies the current time to the kit, so that no output depends on the machine clock. Tests use
    /// <see cref="FixedGrantClock"/>.
    /// </summary>
    public interface IGrantClock
    {
        /// <summary>The current instant, always with a zero offset.</summary>
        DateTimeOffset utcNow { get; }
    }

    /// <summary>
    /// A clock fixed at one instant, for tests and for a repeatable run.
    /// </summary>
    public sealed class FixedGrantClock : IGrantClock
    {
        /// <summary>Creates a clock at one instant.</summary>
        /// <param name="utcNow">The instant to report. Its offset must be zero.</param>
        /// <exception cref="ArgumentException">The offset of <paramref name="utcNow"/> is not zero.</exception>
        public FixedGrantClock(DateTimeOffset utcNow)
        {
            if (utcNow.Offset != TimeSpan.Zero)
            {
                throw new ArgumentException(
                    "The fixed clock instant must use a zero offset, not " + utcNow.Offset.ToString() + ".",
                    nameof(utcNow));
            }
            this.utcNow = utcNow;
        }

        /// <summary>The instant this clock always reports.</summary>
        public DateTimeOffset utcNow { get; }
    }
}
