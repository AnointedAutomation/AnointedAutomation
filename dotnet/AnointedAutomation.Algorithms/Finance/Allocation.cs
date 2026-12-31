// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;

namespace AnointedAutomation.Algorithms.Finance
{
    /// <summary>
    /// Splits a total into rounded parts by weight so the parts still add up to the exact total.
    /// </summary>
    public static class Allocation
    {
        /// <summary>
        /// Splits a total by weights with the largest-remainder method: each part gets its floored share and the leftover
        /// units go to the parts with the largest remainders, so the rounded parts sum to the exact total.
        /// </summary>
        /// <param name="total">The total to split. Must be zero or more and a multiple of the decimal unit.</param>
        /// <param name="weights">The weight of each part. Must not be empty, no weight may be negative and the sum must be greater than zero.</param>
        /// <param name="decimals">The number of decimal places to keep, from 0 to 10.</param>
        /// <returns>One rounded amount per weight, in the same order, whose sum equals <paramref name="total"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="weights"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="decimals"/> is outside 0 to 10, or <paramref name="total"/> is negative.</exception>
        /// <exception cref="ArgumentException"><paramref name="weights"/> is empty, a weight is negative, the weights sum to zero, or <paramref name="total"/> is not a multiple of the decimal unit.</exception>
        /// <example>Splitting 100.00 by [1,1,1] at 2 decimals gives [33.34, 33.33, 33.33].</example>
        [Algorithm(
            "largest-remainder",
            "Split a total by weights so the parts are rounded to a fixed number of decimals and still add up exactly: budget split, commission, payouts, quota per day, credits.",
            "total (decimal >= 0, multiple of 10^-decimals), weights (decimal[], not empty, each >= 0, sum > 0), decimals (int 0-10)",
            "decimal[] with the same length as weights, summing to total",
            "largest-remainder 100.00 [1,1,1] 2 => [33.34, 33.33, 33.33]")]
        public static decimal[] LargestRemainder(decimal total, decimal[] weights, int decimals)
        {
            Validate(total, weights, decimals);
            decimal unit = Unit(decimals);
            EnsureMultipleOfUnit(total, unit);
            decimal sumWeights = SumWeights(weights);
            decimal totalUnits = total / unit;
            decimal[] floorUnits = new decimal[weights.Length];
            decimal[] remainderNumerators = new decimal[weights.Length];
            decimal floorSum = FillFloors(totalUnits, weights, sumWeights, floorUnits, remainderNumerators);
            int leftover = (int)(totalUnits - floorSum);
            bool[] getsExtra = PickExtras(remainderNumerators, leftover);
            return BuildResult(floorUnits, getsExtra, unit);
        }

        private static int BestRemainderIndex(decimal[] remainderNumerators, bool[] getsExtra)
        {
            int bestIndex = -1;
            decimal bestRemainder = -1m;
            for (int i = 0; i < remainderNumerators.Length; i++)
            {
                if (getsExtra[i])
                {
                    continue;
                }

                if (bestIndex < 0 || remainderNumerators[i] > bestRemainder)
                {
                    bestIndex = i;
                    bestRemainder = remainderNumerators[i];
                }
            }

            return bestIndex;
        }

        private static decimal[] BuildResult(decimal[] floorUnits, bool[] getsExtra, decimal unit)
        {
            decimal[] result = new decimal[floorUnits.Length];
            for (int i = 0; i < floorUnits.Length; i++)
            {
                decimal units = floorUnits[i];
                if (getsExtra[i])
                {
                    units = units + 1m;
                }

                result[i] = units * unit;
            }

            return result;
        }

        private static void EnsureMultipleOfUnit(decimal total, decimal unit)
        {
            if (decimal.Remainder(total, unit) != 0m)
            {
                throw new ArgumentException(
                    "The total must be a multiple of " + unit.ToString(CultureInfo.InvariantCulture) + ", but it is " + total.ToString(CultureInfo.InvariantCulture) + ".",
                    nameof(total));
            }
        }

        private static decimal FillFloors(decimal totalUnits, decimal[] weights, decimal sumWeights, decimal[] floorUnits, decimal[] remainderNumerators)
        {
            decimal floorSum = 0m;
            for (int i = 0; i < weights.Length; i++)
            {
                decimal floor = FloorShare(totalUnits, weights[i], sumWeights, out decimal numerator);
                floorUnits[i] = floor;
                remainderNumerators[i] = numerator;
                floorSum = floorSum + floor;
            }

            return floorSum;
        }

        private static decimal FloorShare(decimal totalUnits, decimal weight, decimal sumWeights, out decimal numerator)
        {
            decimal product = totalUnits * weight;
            decimal floor = decimal.Floor(product / sumWeights);
            numerator = product - (floor * sumWeights);
            if (numerator < 0m)
            {
                floor = floor - 1m;
                numerator = product - (floor * sumWeights);
            }

            if (numerator >= sumWeights)
            {
                floor = floor + 1m;
                numerator = product - (floor * sumWeights);
            }

            return floor;
        }

        private static bool[] PickExtras(decimal[] remainderNumerators, int leftover)
        {
            bool[] getsExtra = new bool[remainderNumerators.Length];
            for (int picked = 0; picked < leftover; picked++)
            {
                int bestIndex = BestRemainderIndex(remainderNumerators, getsExtra);
                if (bestIndex >= 0)
                {
                    getsExtra[bestIndex] = true;
                }
            }

            return getsExtra;
        }

        private static decimal SumWeights(decimal[] weights)
        {
            decimal sumWeights = 0m;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] < 0m)
                {
                    throw new ArgumentException(
                        "A weight must be zero or more, but weight " + i + " is " + weights[i] + ".",
                        nameof(weights));
                }

                sumWeights = sumWeights + weights[i];
            }

            if (sumWeights == 0m)
            {
                throw new ArgumentException("The sum of the weights must be greater than zero.", nameof(weights));
            }

            return sumWeights;
        }

        private static decimal Unit(int decimals)
        {
            decimal unit = 1m;
            for (int i = 0; i < decimals; i++)
            {
                unit = unit / 10m;
            }

            return unit;
        }

        private static void Validate(decimal total, decimal[] weights, int decimals)
        {
            if (weights == null)
            {
                throw new ArgumentNullException(nameof(weights));
            }

            if (decimals < 0 || decimals > 10)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(decimals),
                    "The number of decimals must be between 0 and 10, but it is " + decimals + ".");
            }

            if (total < 0m)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(total),
                    "The total must be zero or more, but it is " + total + ".");
            }

            if (weights.Length == 0)
            {
                throw new ArgumentException("The weights must not be empty.", nameof(weights));
            }
        }
    }
}
