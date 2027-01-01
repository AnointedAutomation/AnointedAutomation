// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️


using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Algorithms.Calendar
{
    /// <summary>
    /// Working days: count or step Monday to Friday, minus the given holidays.
    /// </summary>
    public static class BusinessDays
    {
        /// <summary>
        /// Steps forward from start one calendar day at a time, counting the working days, until the count reaches
        /// businessDays, and returns that day.
        /// </summary>
        /// <param name="start">The day to step from. A count of zero returns it unchanged.</param>
        /// <param name="businessDays">How many working days to step forward. Must be zero or greater.</param>
        /// <param name="holidays">The days to remove even when they are working days. May not be null.</param>
        /// <returns>The day that is businessDays working days after start.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="holidays"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="businessDays"/> is negative.</exception>
        /// <example>2026-12-17 plus one working day: <c>BusinessDays.Add</c> returns 2026-12-18.</example>
        [Algorithm(
            "business-days-add",
            "Count or step working days: Monday to Friday, minus the given holidays.",
            "start (DateOnly), businessDays (int >= 0), holidays (IReadOnlySet<DateOnly>)",
            "DateOnly, the business day that is businessDays steps forward from start",
            "business-days-add 2026-12-17 1 => 2026-12-18",
            "calendar-arithmetic",
            "ISO 8601-1:2019, Date and time — Representations for information interchange.",
            "Monday-Friday work week; holidays are caller-supplied; no time zone or daylight-saving time.",
            Evidence.DesignTool,
            "business calendar",
            inProcessOnly = true)]
        public static DateOnly Add(DateOnly start, int businessDays, IReadOnlySet<DateOnly> holidays)
        {
            if (holidays == null)
            {
                throw new ArgumentNullException(nameof(holidays));
            }

            if (businessDays < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(businessDays),
                    "The businessDays must not be negative, but it is " + businessDays + ".");
            }

            if (businessDays == 0)
            {
                return start;
            }

            DateOnly current = start;
            int counted = 0;
            while (counted < businessDays)
            {
                current = current.AddDays(1);
                if (IsBusinessDay(current, holidays))
                {
                    counted++;
                }
            }

            return current;
        }

        /// <summary>
        /// Counts the working days d with start &lt; d &lt;= end, where a working day is a Monday to Friday that is not
        /// in the holidays. A range that runs backwards is the negated count, and an empty range counts zero.
        /// </summary>
        /// <param name="start">The first day to exclude.</param>
        /// <param name="end">The last day to include.</param>
        /// <param name="holidays">The days to remove even when they are working days. May not be null.</param>
        /// <returns>The count of working days in (start, end], negated when end is below start.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="holidays"/> is null.</exception>
        /// <example>From 2026-12-17 to 2026-12-21, no holidays: <c>BusinessDays.Between</c> returns 2.</example>
        [Algorithm(
            "business-days-between",
            "Count or step working days: Monday to Friday, minus the given holidays.",
            "start (DateOnly), end (DateOnly), holidays (IReadOnlySet<DateOnly>)",
            "int, the count of working days in (start, end], negated when end is below start",
            "business-days-between 2026-12-17 2026-12-21 => 2",
            "calendar-arithmetic",
            "ISO 8601-1:2019, Date and time — Representations for information interchange.",
            "Monday-Friday work week; holidays are caller-supplied; no time zone or daylight-saving time.",
            Evidence.DesignTool,
            "business calendar",
            inProcessOnly = true)]
        public static int Between(DateOnly start, DateOnly end, IReadOnlySet<DateOnly> holidays)
        {
            if (holidays == null)
            {
                throw new ArgumentNullException(nameof(holidays));
            }

            if (end < start)
            {
                return -CountWorkingDays(end, start, holidays);
            }

            return CountWorkingDays(start, end, holidays);
        }

        /// <summary>
        /// Counts the holidays that fall in (first, last] and are working days, so a holiday on a weekend is not
        /// subtracted twice.
        /// </summary>
        /// <param name="first">The first day to exclude.</param>
        /// <param name="last">The last day to include.</param>
        /// <param name="holidays">The days to remove.</param>
        /// <returns>The number of holidays in (first, last] that are working days.</returns>
        private static int CountHolidaysInRange(DateOnly first, DateOnly last, IReadOnlySet<DateOnly> holidays)
        {
            int count = holidays.Count(holiday => holiday > first && holiday <= last && IsWeekday(holiday));
            return count;
        }

        /// <summary>
        /// Counts the working days in the closed range [first, last], where a working day is a Monday to Friday. The
        /// count is full weeks times five plus the remainder, so it does not walk the days one by one.
        /// </summary>
        /// <param name="first">The first day of the range.</param>
        /// <param name="last">The last day of the range.</param>
        /// <returns>The number of Monday to Friday days in [first, last].</returns>
        private static int CountWeekdays(DateOnly first, DateOnly last)
        {
            if (last < first)
            {
                return 0;
            }

            long totalDays = last.DayNumber - first.DayNumber + 1;
            long fullWeeks = totalDays / 7;
            int count = (int)(fullWeeks * 5);
            int remainder = (int)(totalDays - fullWeeks * 7);
            DateOnly tailStart = first.AddDays((int)(fullWeeks * 7));
            for (int i = 0; i < remainder; i++)
            {
                DayOfWeek dayOfWeek = tailStart.AddDays(i).DayOfWeek;
                if (dayOfWeek != DayOfWeek.Saturday && dayOfWeek != DayOfWeek.Sunday)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Counts the working days in (first, last], where first is not after last, and subtracts the holidays that
        /// fall in that range and are working days.
        /// </summary>
        /// <param name="first">The first day to exclude.</param>
        /// <param name="last">The last day to include.</param>
        /// <param name="holidays">The days to remove.</param>
        /// <returns>The number of working days in (first, last].</returns>
        private static int CountWorkingDays(DateOnly first, DateOnly last, IReadOnlySet<DateOnly> holidays)
        {
            int count = CountWeekdays(first.AddDays(1), last);
            count -= CountHolidaysInRange(first, last, holidays);
            return count;
        }

        /// <summary>
        /// Tells whether a day is a working day: a Monday to Friday that is not in the holidays.
        /// </summary>
        /// <param name="day">The day to check.</param>
        /// <param name="holidays">The days that are removed.</param>
        /// <returns>True when the day is a working day.</returns>
        private static bool IsBusinessDay(DateOnly day, IReadOnlySet<DateOnly> holidays)
        {
            if (!IsWeekday(day))
            {
                return false;
            }

            return !holidays.Contains(day);
        }

        /// <summary>
        /// Tells whether a day is a Monday to Friday, so a holiday on a weekend is never a working day.
        /// </summary>
        /// <param name="day">The day to check.</param>
        /// <returns>True when the day is Monday to Friday.</returns>
        private static bool IsWeekday(DateOnly day)
        {
            DayOfWeek dayOfWeek = day.DayOfWeek;
            return dayOfWeek != DayOfWeek.Saturday && dayOfWeek != DayOfWeek.Sunday;
        }
    }
}
