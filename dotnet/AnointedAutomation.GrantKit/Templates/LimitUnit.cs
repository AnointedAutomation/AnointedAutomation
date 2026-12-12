// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>The unit a report field's limit is counted in. <see cref="None"/> is the undetermined value: a field
    /// with a limit always names its unit.</summary>
    public enum LimitUnit
    {
        /// <summary>No limit, or not determined.</summary>
        None = 0,

        /// <summary>The limit counts characters, that is Unicode text elements.</summary>
        Characters = 1,

        /// <summary>The limit counts words, by the chosen <see cref="Trimming.WordCounting"/> rule.</summary>
        Words = 2
    }

    /// <summary>The most a report field takes, in one unit. Immutable.</summary>
    public sealed class Limit
    {
        /// <summary>Creates a limit.</summary>
        /// <param name="count">The most the field takes. 1 or more.</param>
        /// <param name="unit">Words or characters.</param>
        /// <exception cref="ArgumentOutOfRangeException">The count is below 1.</exception>
        /// <exception cref="ArgumentException">The unit is not words or characters.</exception>
        public Limit(int count, LimitUnit unit)
        {
            if (count < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(count),
                    "A limit is 1 or more, not " + count.ToString(CultureInfo.InvariantCulture) + ".");
            }
            if (unit != LimitUnit.Words && unit != LimitUnit.Characters)
            {
                throw new ArgumentException("A limit counts words or characters.", nameof(unit));
            }
            this.count = count;
            this.unit = unit;
        }

        /// <summary>The most the field takes, in <see cref="unit"/>.</summary>
        public int count { get; }

        /// <summary>The unit of the limit.</summary>
        public LimitUnit unit { get; }
    }
}
