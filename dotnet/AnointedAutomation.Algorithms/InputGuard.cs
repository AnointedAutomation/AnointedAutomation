// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Algorithms
{
    /// <summary>
    /// Checks the arguments of the scalar algorithms, so an input that has no answer is refused where it is typed instead
    /// of being answered with NaN or a wrapped number.
    /// </summary>
    internal static class InputGuard
    {

        /// <summary>
        /// Refuses an alignment that is not a power of two greater than zero, because the bit mask the alignment is
        /// applied with only names a whole number of groups for such an alignment.
        /// </summary>
        /// <param name="alignment">The alignment to check.</param>
        /// <returns>The mask, which is the alignment minus one.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The alignment is not a power of two greater than zero.</exception>
        internal static int AlignmentMask(int alignment)
        {
            if (alignment <= 0 || (alignment & (alignment - 1)) != 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(alignment),
                    "The alignment must be a power of two greater than zero, but it is " + alignment + ".");
            }

            return alignment - 1;
        }

        /// <summary>
        /// Refuses a minimum that is not below the maximum, because a range needs two ends and a fraction of it cannot
        /// be taken from one.
        /// </summary>
        /// <param name="min">The lower end.</param>
        /// <param name="max">The upper end.</param>
        /// <param name="maximumName">The parameter name of the upper end, used in the error message.</param>
        /// <exception cref="ArgumentException">The minimum is not below the maximum.</exception>
        internal static void Increasing(double min, double max, string maximumName)
        {
            if (!(min < max))
            {
                throw new ArgumentException(
                    "The maximum must be greater than the minimum, but the range is [" + min + ", " + max + "].",
                    maximumName);
            }
        }
        /// <summary>
        /// Refuses NaN, because every arithmetic answer with NaN in it is NaN and no caller can act on that.
        /// </summary>
        /// <param name="value">The value to check.</param>
        /// <param name="parameterName">The parameter name, used in the error message.</param>
        /// <exception cref="ArgumentOutOfRangeException">The value is NaN.</exception>
        internal static void NotNaN(double value, string parameterName)
        {
            if (double.IsNaN(value))
            {
                throw new ArgumentOutOfRangeException(parameterName, "The value must be a number, but it is NaN.");
            }
        }

        /// <summary>
        /// Refuses a length that is zero or negative, because a period of no size cannot place a value on a grid.
        /// </summary>
        /// <param name="value">The value to check.</param>
        /// <param name="parameterName">The parameter name, used in the error message.</param>
        /// <exception cref="ArgumentOutOfRangeException">The value is zero or negative.</exception>
        internal static void PositiveLong(long value, string parameterName)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    "The value must be greater than zero, but it is " + value + ".");
            }
        }

        /// <summary>
        /// Refuses a step that is not greater than zero, or that is infinite, because a step of no size cannot place a
        /// value on a grid and an endless one has no grid at all.
        /// </summary>
        /// <param name="step">The step to check.</param>
        /// <param name="parameterName">The parameter name, used in the error message.</param>
        /// <exception cref="ArgumentOutOfRangeException">The step is zero, negative, NaN or infinite.</exception>
        internal static void PositiveStep(double step, string parameterName)
        {
            if (!(step > 0) || double.IsInfinity(step))
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    "The step must be greater than zero and finite, but it is " + step + ".");
            }
        }
    }
}
