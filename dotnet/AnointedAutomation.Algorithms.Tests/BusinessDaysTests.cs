// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Algorithms.Calendar;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for the business day algorithms: Between counts the working days in (start, end] minus the given
    /// holidays, Add steps forward to the n-th working day, and an input with no answer is refused.
    /// </summary>
    public class BusinessDaysTests
    {
        private static readonly IReadOnlySet<DateOnly> NoHolidays = new HashSet<DateOnly>();

        /// <summary>
        /// Proves that five working days after 2026-12-17 end on Thursday 24.
        /// </summary>
        [Fact]
        public void Add_FiveFromThursday_ReturnsFifth()
        {
            DateOnly result = BusinessDays.Add(new DateOnly(2026, 12, 17), 5, NoHolidays);

            Assert.Equal(new DateOnly(2026, 12, 24), result);
        }

        /// <summary>
        /// Proves that a holiday on the first candidate skips to the next working day.
        /// </summary>
        [Fact]
        public void Add_HolidayOnFirstCandidate_IsSkipped()
        {
            IReadOnlySet<DateOnly> holidays = new HashSet<DateOnly> { new DateOnly(2026, 12, 18) };
            DateOnly result = BusinessDays.Add(new DateOnly(2026, 12, 17), 1, holidays);

            Assert.Equal(new DateOnly(2026, 12, 21), result);
        }

        /// <summary>
        /// Proves that a negative count is refused, because a negative count has no working day to step to.
        /// </summary>
        [Fact]
        public void Add_NegativeCount_Throws()
        {
            ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(
                () => BusinessDays.Add(new DateOnly(2026, 12, 17), -1, NoHolidays));

            Assert.Equal("businessDays", error.ParamName);
        }

        /// <summary>
        /// Proves that a null holidays set is refused for Add as well.
        /// </summary>
        [Fact]
        public void Add_NullHolidays_Throws()
        {
            ArgumentNullException error = Assert.Throws<ArgumentNullException>(
                () => BusinessDays.Add(new DateOnly(2026, 12, 17), 1, null!));

            Assert.Equal("holidays", error.ParamName);
        }

        /// <summary>
        /// Proves that one working day after a Friday steps over the weekend to Monday 21.
        /// </summary>
        [Fact]
        public void Add_OneFromFriday_ReturnsMonday()
        {
            DateOnly result = BusinessDays.Add(new DateOnly(2026, 12, 18), 1, NoHolidays);

            Assert.Equal(new DateOnly(2026, 12, 21), result);
        }

        /// <summary>
        /// Proves that one working day after a Saturday also steps over the weekend to Monday 21.
        /// </summary>
        [Fact]
        public void Add_OneFromSaturday_ReturnsMonday()
        {
            DateOnly result = BusinessDays.Add(new DateOnly(2026, 12, 19), 1, NoHolidays);

            Assert.Equal(new DateOnly(2026, 12, 21), result);
        }

        /// <summary>
        /// Proves that one working day after 2026-12-17 is Friday 18.
        /// </summary>
        [Fact]
        public void Add_OneFromThursday_ReturnsFriday()
        {
            DateOnly result = BusinessDays.Add(new DateOnly(2026, 12, 17), 1, NoHolidays);

            Assert.Equal(new DateOnly(2026, 12, 18), result);
        }

        /// <summary>
        /// Proves that a count of zero returns the start unchanged.
        /// </summary>
        [Fact]
        public void Add_Zero_ReturnsStart()
        {
            DateOnly result = BusinessDays.Add(new DateOnly(2026, 12, 17), 0, NoHolidays);

            Assert.Equal(new DateOnly(2026, 12, 17), result);
        }

        /// <summary>
        /// Proves that a holiday on a weekend is not double counted, because the weekend days are not working days.
        /// </summary>
        [Fact]
        public void Between_HolidayOnWeekend_IsNotDoubleCounted()
        {
            IReadOnlySet<DateOnly> holidays = new HashSet<DateOnly> { new DateOnly(2026, 12, 19) };
            int count = BusinessDays.Between(new DateOnly(2026, 12, 17), new DateOnly(2026, 12, 21), holidays);

            Assert.Equal(2, count);
        }

        /// <summary>
        /// Proves that a holiday on a working day is removed from the count.
        /// </summary>
        [Fact]
        public void Between_HolidayOnWorkingDay_IsRemoved()
        {
            IReadOnlySet<DateOnly> holidays = new HashSet<DateOnly> { new DateOnly(2026, 12, 21) };
            int count = BusinessDays.Between(new DateOnly(2026, 12, 17), new DateOnly(2026, 12, 21), holidays);

            Assert.Equal(1, count);
        }

        /// <summary>
        /// Proves that a holiday outside the range does not change the count.
        /// </summary>
        [Fact]
        public void Between_HolidayOutsideRange_IsIgnored()
        {
            IReadOnlySet<DateOnly> holidays = new HashSet<DateOnly> { new DateOnly(2026, 12, 25) };
            int count = BusinessDays.Between(new DateOnly(2026, 12, 17), new DateOnly(2026, 12, 21), holidays);

            Assert.Equal(2, count);
        }

        /// <summary>
        /// Proves that a null holidays set is refused, because the holidays are required.
        /// </summary>
        [Fact]
        public void Between_NullHolidays_Throws()
        {
            ArgumentNullException error = Assert.Throws<ArgumentNullException>(
                () => BusinessDays.Between(new DateOnly(2026, 12, 17), new DateOnly(2026, 12, 21), null!));

            Assert.Equal("holidays", error.ParamName);
        }

        /// <summary>
        /// Proves that a range that runs backwards is the negated count of the forward range.
        /// </summary>
        [Fact]
        public void Between_ReverseRange_ReturnsNegatedCount()
        {
            int count = BusinessDays.Between(new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 17), NoHolidays);

            Assert.Equal(-2, count);
        }

        /// <summary>
        /// Proves that a range with equal ends counts zero, because no day is after the start and not after the end.
        /// </summary>
        [Fact]
        public void Between_SameDay_ReturnsZero()
        {
            int count = BusinessDays.Between(new DateOnly(2026, 12, 17), new DateOnly(2026, 12, 17), NoHolidays);

            Assert.Equal(0, count);
        }

        /// <summary>
        /// Proves that between 2026-12-17 and 2026-12-24 counts the five working days of that week.
        /// </summary>
        [Fact]
        public void Between_ThuToNextThu_NoHolidays_ReturnsFive()
        {
            int count = BusinessDays.Between(new DateOnly(2026, 12, 17), new DateOnly(2026, 12, 24), NoHolidays);

            Assert.Equal(5, count);
        }

        /// <summary>
        /// Proves that between 2026-12-17 and 2026-12-21 counts the two working days, Friday 18 and Monday 21.
        /// </summary>
        [Fact]
        public void Between_ThuToTue_NoHolidays_ReturnsTwo()
        {
            int count = BusinessDays.Between(new DateOnly(2026, 12, 17), new DateOnly(2026, 12, 21), NoHolidays);

            Assert.Equal(2, count);
        }
    }
}
