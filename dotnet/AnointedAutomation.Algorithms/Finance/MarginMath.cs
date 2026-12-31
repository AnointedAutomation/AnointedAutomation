// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Algorithms.Finance
{
    /// <summary>
    /// Margin and pricing helpers for commerce and finance.
    /// </summary>
    public static class MarginMath
    {
        /// <summary>
        /// Rounds a value up to the smallest value at or above it whose remainder modulo a step equals a fixed ending,
        /// such as charm prices ending in .99.
        /// </summary>
        /// <param name="value">The value to round up. Must not be negative.</param>
        /// <param name="step">The step size. Must be greater than zero.</param>
        /// <param name="ending">The fixed ending within one step. Must be in [0, step).</param>
        /// <returns>The smallest value at or above <paramref name="value"/> whose remainder modulo <paramref name="step"/> equals <paramref name="ending"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is negative, <paramref name="step"/> is zero or negative, or <paramref name="ending"/> is negative or not less than <paramref name="step"/>.</exception>
        [Algorithm(
            "round-up-to-ending",
            "Charm rounding: smallest value at or above x whose remainder modulo a step equals a fixed ending, such as x.99 prices.",
            "value (decimal >= 0), step (decimal > 0), ending (decimal in [0, step))",
            "decimal",
            "round-up-to-ending 12.30 1 0.99 => 12.99")]
        public static decimal RoundUpToEnding(decimal value, decimal step, decimal ending)
        {
            if (value < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "The value must not be negative, but it is " + value + ".");
            }

            if (step <= 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(step), "The step must be greater than zero, but it is " + step + ".");
            }

            if (ending < 0m || ending >= step)
            {
                throw new ArgumentOutOfRangeException(nameof(ending), "The ending must be in [0, step), but it is " + ending + " for step " + step + ".");
            }

            decimal baseValue = Math.Floor(value / step) * step;
            decimal candidate = baseValue + ending;
            if (candidate >= value)
            {
                return candidate;
            }

            return candidate + step;
        }
    }
}
