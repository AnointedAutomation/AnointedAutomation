// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Scheduling
{
    /// <summary>
    /// Static calculator for recurrence occurrences.
    /// </summary>
    public static class RecurrenceCalculator
    {
        /// <summary>
        /// Maximum number of occurrences allowed per call.
        /// </summary>
        public const int MaxOccurrences = 10000;

        /// <summary>
        /// Returns all occurrences strictly after <paramref name="afterExclusive"/> and on or before <paramref name="untilInclusive"/>.
        /// </summary>
        /// <param name="rule">The recurrence rule.</param>
        /// <param name="afterExclusive">The exclusive start instant (UTC).</param>
        /// <param name="untilInclusive">The inclusive end instant (UTC).</param>
        /// <returns>A read-only list of UTC <see cref="DateTimeOffset"/> values (Offset == TimeSpan.Zero).</returns>
        /// <exception cref="ArgumentNullException"><paramref name="rule"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="untilInclusive"/> is before <paramref name="afterExclusive"/>, or the number of occurrences would exceed MaxOccurrences.</exception>
        public static IReadOnlyList<DateTimeOffset> Between(RecurrenceRule rule, DateTimeOffset afterExclusive, DateTimeOffset untilInclusive)
        {
            if (rule == null)
            {
                throw new ArgumentNullException(nameof(rule));
            }

            if (untilInclusive < afterExclusive)
            {
                throw new ArgumentException(
                    "untilInclusive must not be before afterExclusive.",
                    nameof(untilInclusive));
            }

            List<DateTimeOffset> results = new List<DateTimeOffset>();
            int k = GetStartingIndex(rule, afterExclusive);

            while (true)
            {
                DateTimeOffset occurrence = GetOccurrence(rule, k);
                if (occurrence > untilInclusive)
                {
                    break;
                }

                if (results.Count >= MaxOccurrences)
                {
                    throw new ArgumentException(
                        "The number of occurrences exceeds the maximum of " + MaxOccurrences + ".",
                        nameof(untilInclusive));
                }

                results.Add(occurrence);
                k++;
            }

            return results;
        }

        /// <summary>
        /// Returns the first occurrence strictly after <paramref name="afterExclusive"/>.
        /// </summary>
        /// <param name="rule">The recurrence rule.</param>
        /// <param name="afterExclusive">The exclusive start instant (UTC).</param>
        /// <returns>The first occurrence as a UTC <see cref="DateTimeOffset"/> (Offset == TimeSpan.Zero).</returns>
        /// <exception cref="ArgumentNullException"><paramref name="rule"/> is null.</exception>
        public static DateTimeOffset Next(RecurrenceRule rule, DateTimeOffset afterExclusive)
        {
            if (rule == null)
            {
                throw new ArgumentNullException(nameof(rule));
            }

            List<DateTimeOffset> results = TakeCore(rule, afterExclusive, 1);
            return results[0];
        }

        /// <summary>
        /// Returns the first <paramref name="count"/> occurrences strictly after <paramref name="afterExclusive"/>.
        /// </summary>
        /// <param name="rule">The recurrence rule.</param>
        /// <param name="afterExclusive">The exclusive start instant (UTC).</param>
        /// <param name="count">Number of occurrences to return (1..MaxOccurrences).</param>
        /// <returns>A read-only list of UTC <see cref="DateTimeOffset"/> values (Offset == TimeSpan.Zero).</returns>
        /// <exception cref="ArgumentNullException"><paramref name="rule"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is not in 1..MaxOccurrences.</exception>
        public static IReadOnlyList<DateTimeOffset> Take(RecurrenceRule rule, DateTimeOffset afterExclusive, int count)
        {
            if (rule == null)
            {
                throw new ArgumentNullException(nameof(rule));
            }

            if (count < 1 || count > MaxOccurrences)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(count),
                    count,
                    "Count must be between 1 and " + MaxOccurrences + ", but it is " + count + ".");
            }

            return TakeCore(rule, afterExclusive, count);
        }

        /// <summary>Computes the occurrence with a given index from the rule anchor.</summary>
        /// <param name="rule">The recurrence rule.</param>
        /// <param name="k">The zero-based index of the occurrence counted from the anchor.</param>
        /// <returns>The occurrence in the rule time zone.</returns>
        private static DateTimeOffset GetOccurrence(RecurrenceRule rule, long k)
        {
            DateTime local;
            if (rule.Frequency == RecurrenceFrequency.Daily)
            {
                local = rule.AnchorLocal.AddDays(k * rule.Interval);
            }
            else if (rule.Frequency == RecurrenceFrequency.Weekly)
            {
                local = rule.AnchorLocal.AddDays(7L * k * rule.Interval);
            }
            else
            {
                long totalMonths = checked(rule.AnchorLocal.Month - 1 + checked(k * rule.Interval));
                long yearOffset = totalMonths / 12;
                int targetMonth = (int)(totalMonths % 12) + 1;
                int year = checked(rule.AnchorLocal.Year + (int)yearOffset);

                int day = rule.AnchorLocal.Day;
                int daysInMonth = DateTime.DaysInMonth(year, targetMonth);
                if (day > daysInMonth)
                {
                    day = daysInMonth;
                }

                local = new DateTime(year, targetMonth, day, rule.AnchorLocal.Hour, rule.AnchorLocal.Minute, rule.AnchorLocal.Second, rule.AnchorLocal.Millisecond, DateTimeKind.Unspecified);
            }

            return LocalTimeResolver.ToInstant(local, rule.TimeZone);
        }

        /// <summary>Finds the index of the first occurrence worth examining after an instant.</summary>
        /// <param name="rule">The recurrence rule.</param>
        /// <param name="afterExclusive">The instant the occurrences must follow.</param>
        /// <returns>The starting index.</returns>
        private static int GetStartingIndex(RecurrenceRule rule, DateTimeOffset afterExclusive)
        {
            DateTimeOffset afterInZone = TimeZoneInfo.ConvertTime(afterExclusive, rule.TimeZone);
            DateTime afterLocal = afterInZone.DateTime;

            long k = 0;

            if (rule.Frequency == RecurrenceFrequency.Monthly)
            {
                int anchorYear = rule.AnchorLocal.Year;
                int anchorMonth = rule.AnchorLocal.Month;
                int afterYear = afterLocal.Year;
                int afterMonth = afterLocal.Month;

                long monthsDiff = (long)(afterYear - anchorYear) * 12 + (afterMonth - anchorMonth);

                if (afterLocal.Day < rule.AnchorLocal.Day)
                {
                    monthsDiff--;
                }

                k = monthsDiff / rule.Interval;
            }
            else
            {
                TimeSpan diff = afterLocal - rule.AnchorLocal;
                long daysDiff = (long)Math.Floor(diff.TotalDays);

                if (rule.Frequency == RecurrenceFrequency.Weekly)
                {
                    k = daysDiff / (7L * rule.Interval);
                }
                else
                {
                    k = daysDiff / rule.Interval;
                }
            }

            if (k < 0)
            {
                k = 0;
            }

            while (true)
            {
                DateTimeOffset candidate = GetOccurrence(rule, k);
                if (candidate > afterExclusive)
                {
                    break;
                }
                k++;
            }

            return (int)k;
        }

        /// <summary>Collects the next occurrences after an instant.</summary>
        /// <param name="rule">The recurrence rule.</param>
        /// <param name="afterExclusive">The instant the occurrences must follow.</param>
        /// <param name="count">How many occurrences to collect.</param>
        /// <returns>The occurrences in order.</returns>
        private static List<DateTimeOffset> TakeCore(RecurrenceRule rule, DateTimeOffset afterExclusive, int count)
        {
            List<DateTimeOffset> results = new List<DateTimeOffset>();
            int k = GetStartingIndex(rule, afterExclusive);

            while (results.Count < count)
            {
                DateTimeOffset occurrence = GetOccurrence(rule, k);
                if (occurrence > afterExclusive)
                {
                    results.Add(occurrence);
                }
                k++;
            }

            return results;
        }
    }
}