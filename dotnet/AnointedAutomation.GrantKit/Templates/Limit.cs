// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>The unit of a template field limit.</summary>
    public enum LimitUnit
    {
        /// <summary>Not determined; a <see cref="Limit"/> rejects it.</summary>
        None = 0,

        /// <summary>A word limit.</summary>
        Words = 1,

        /// <summary>A character limit.</summary>
        Characters = 2,
    }

    /// <summary>
    /// The most a funder form allows for one field, in words or in characters.
    /// </summary>
    public sealed class Limit
    {
        /// <summary>Creates a limit.</summary>
        /// <param name="max">The maximum, 1 or more.</param>
        /// <param name="unit">Words or characters. <see cref="LimitUnit.None"/> is rejected.</param>
        /// <exception cref="ArgumentException">The maximum is below 1, or the unit is None.</exception>
        public Limit(int max, LimitUnit unit)
        {
            if (max < 1)
            {
                throw new ArgumentException("A limit must be 1 or more, not " + max + ".", nameof(max));
            }
            if (unit == LimitUnit.None)
            {
                throw new ArgumentException("A limit needs a unit of Words or Characters.", nameof(unit));
            }
            this.max = max;
            this.unit = unit;
        }

        /// <summary>The maximum, 1 or more.</summary>
        public int max { get; }

        /// <summary>Words or characters.</summary>
        public LimitUnit unit { get; }
    }
}
