// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Algorithms.Scheduling
{
    /// <summary>
    /// Whole-number capacity counts, for how much work fits in a limit after a reserve is kept.
    /// </summary>
    public static class CapacityMath
    {
        /// <summary>
        /// Counts how many equal jobs fit in free capacity after a reserve is kept, capped at a maximum. The count is
        /// the whole number of jobs whose total cost fits: floor((freeCapacity - reserve) / costPerJob), clamped to
        /// [0, maxJobs].
        /// </summary>
        /// <param name="freeCapacity">The free capacity available, in the same unit as <paramref name="costPerJob"/>.</param>
        /// <param name="reserve">The capacity kept aside and not used for jobs. Must be zero or greater.</param>
        /// <param name="costPerJob">The capacity one job uses. Must be greater than zero.</param>
        /// <param name="maxJobs">The most jobs to return, even when more fit. Must be zero or greater.</param>
        /// <returns>The number of jobs that fit, from 0 to <paramref name="maxJobs"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="costPerJob"/> is zero or less, <paramref name="reserve"/> is less than zero, or
        /// <paramref name="maxJobs"/> is less than zero.
        /// </exception>
        /// <example>64 free, 16 reserved, 18 per job, at most 3: <c>FitCount(64, 16, 18, 3)</c> returns 2.</example>
        [Algorithm(
            "fit-count",
            "How many equal jobs fit in free capacity after keeping a reserve, capped by a max: connection pools, batch slots, worker capacity.",
            "freeCapacity (long), reserve (long >= 0), costPerJob (long > 0), maxJobs (int >= 0)",
            "int in [0, maxJobs]",
            "fit-count 64 16 18 3 => 2")]
        public static int FitCount(long freeCapacity, long reserve, long costPerJob, int maxJobs)
        {
            if (reserve < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(reserve),
                    "The reserve must be zero or greater, but it is " + reserve + ".");
            }

            if (costPerJob <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(costPerJob),
                    "The cost per job must be greater than zero, but it is " + costPerJob + ".");
            }

            if (maxJobs < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxJobs),
                    "The maximum jobs must be zero or greater, but it is " + maxJobs + ".");
            }

            if (freeCapacity < reserve)
            {
                return 0;
            }

            long available = freeCapacity - reserve;
            long count = available / costPerJob;
            if (count <= 0)
            {
                return 0;
            }

            if (count >= maxJobs)
            {
                return maxJobs;
            }

            return (int)count;
        }
    }
}
