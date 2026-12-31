// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Scheduling;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Xunit;

namespace AnointedAutomation.Scheduling.Tests
{
    /// <summary>Tests for calculating the occurrences of recurrence rules.</summary>
    public class RecurrenceCalculatorTests
    {

        /// <summary>Proves Between returns all occurrences when exactly MaxOccurrences fall in the window.</summary>
        [Fact]
        public void Between_ExactlyMaxOccurrences_ReturnsAll()
        {
            TimeZoneInfo ny = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
            RecurrenceRule rule = new RecurrenceRule(
                new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Unspecified),
                ny,
                RecurrenceFrequency.Daily,
                1);

            DateTimeOffset after = new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero);
            DateTimeOffset until = new DateTimeOffset(2027, 1, 1, 15, 0, 0, TimeSpan.Zero).AddDays(RecurrenceCalculator.MaxOccurrences - 1);

            IReadOnlyList<DateTimeOffset> results = RecurrenceCalculator.Between(rule, after, until);

            Assert.Equal(RecurrenceCalculator.MaxOccurrences, results.Count);
        }

        /// <summary>Proves Between throws when more than MaxOccurrences fall in the window.</summary>
        [Fact]
        public void Between_MoreThanMaxOccurrences_Throws()
        {
            TimeZoneInfo ny = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
            RecurrenceRule rule = new RecurrenceRule(
                new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Unspecified),
                ny,
                RecurrenceFrequency.Daily,
                1);

            DateTimeOffset after = new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero);
            DateTimeOffset until = new DateTimeOffset(2027, 1, 1, 15, 0, 0, TimeSpan.Zero).AddDays(RecurrenceCalculator.MaxOccurrences);

            Assert.Throws<ArgumentException>(() =>
                RecurrenceCalculator.Between(rule, after, until));
        }

        /// <summary>Proves start is exclusive and end is inclusive: when after equals an occurrence it is excluded; when until equals a later occurrence it is included.</summary>
        [Fact]
        public void Between_StartExclusiveEndInclusive()
        {
            TimeZoneInfo ny = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
            RecurrenceRule rule = new RecurrenceRule(
                new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Unspecified),
                ny,
                RecurrenceFrequency.Daily,
                1);

            DateTimeOffset occurrence1 = new DateTimeOffset(2027, 1, 5, 15, 0, 0, TimeSpan.Zero);
            DateTimeOffset occurrence3 = new DateTimeOffset(2027, 1, 7, 15, 0, 0, TimeSpan.Zero);

            IReadOnlyList<DateTimeOffset> results = RecurrenceCalculator.Between(rule, occurrence1, occurrence3);

            Assert.Equal(2, results.Count);
            Assert.Equal(new DateTimeOffset(2027, 1, 6, 15, 0, 0, TimeSpan.Zero), results[0]);
            Assert.Equal(new DateTimeOffset(2027, 1, 7, 15, 0, 0, TimeSpan.Zero), results[1]);
        }

        /// <summary>Proves Between throws when until is before after.</summary>
        [Fact]
        public void Between_UntilBeforeAfter_Throws()
        {
            TimeZoneInfo ny = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
            RecurrenceRule rule = new RecurrenceRule(
                new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Unspecified),
                ny,
                RecurrenceFrequency.Daily,
                1);

            DateTimeOffset after = new DateTimeOffset(2027, 1, 10, 0, 0, 0, TimeSpan.Zero);
            DateTimeOffset until = new DateTimeOffset(2027, 1, 5, 0, 0, 0, TimeSpan.Zero);

            Assert.Throws<ArgumentException>(() =>
                RecurrenceCalculator.Between(rule, after, until));
        }

        /// <summary>Proves Next equals the first element of Take for daily, weekly and monthly rules.</summary>
        [Fact]
        public void Next_EqualsFirstOfTake()
        {
            TimeZoneInfo ny = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

            RecurrenceRule daily = new RecurrenceRule(
                new DateTime(2027, 6, 1, 10, 0, 0, DateTimeKind.Unspecified),
                ny,
                RecurrenceFrequency.Daily,
                1);
            DateTimeOffset after = new DateTimeOffset(2027, 6, 10, 0, 0, 0, TimeSpan.Zero);
            Assert.Equal(RecurrenceCalculator.Take(daily, after, 1)[0], RecurrenceCalculator.Next(daily, after));

            RecurrenceRule weekly = new RecurrenceRule(
                new DateTime(2027, 6, 1, 10, 0, 0, DateTimeKind.Unspecified),
                ny,
                RecurrenceFrequency.Weekly,
                2);
            Assert.Equal(RecurrenceCalculator.Take(weekly, after, 1)[0], RecurrenceCalculator.Next(weekly, after));

            RecurrenceRule monthly = new RecurrenceRule(
                new DateTime(2027, 6, 1, 10, 0, 0, DateTimeKind.Unspecified),
                ny,
                RecurrenceFrequency.Monthly,
                1);
            Assert.Equal(RecurrenceCalculator.Take(monthly, after, 1)[0], RecurrenceCalculator.Next(monthly, after));
        }

        /// <summary>Proves the README quick-start example compiles as written and returns the documented instants.</summary>
        [Fact]
        public void ReadmeExample_Compiles_AndRuns()
        {
            TimeZoneInfo ny = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
            RecurrenceRule rule = new RecurrenceRule(
                anchorLocal: new DateTime(2027, 1, 31, 10, 0, 0, DateTimeKind.Unspecified),
                timeZone: ny,
                frequency: RecurrenceFrequency.Monthly,
                interval: 1);

            DateTimeOffset after = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
            List<DateTimeOffset> occurrences = RecurrenceCalculator.Take(rule, after, 3).ToList();

            AssertMonthEnds(occurrences);
        }

        /// <summary>Proves the arithmetic start index works: anchor 2000-01-01 daily, after 2027-06-01 finishes under 50ms.</summary>
        [Fact]
        public void Take_AfterFarFromAnchor_UsesArithmeticStart()
        {
            TimeZoneInfo ny = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
            RecurrenceRule rule = new RecurrenceRule(
                new DateTime(2000, 1, 1, 10, 0, 0, DateTimeKind.Unspecified),
                ny,
                RecurrenceFrequency.Daily,
                1);

            DateTimeOffset after = new DateTimeOffset(2027, 6, 1, 0, 0, 0, TimeSpan.Zero);

            Stopwatch sw = Stopwatch.StartNew();
            IReadOnlyList<DateTimeOffset> occurrences = RecurrenceCalculator.Take(rule, after, 1);
            sw.Stop();

            Assert.True(sw.ElapsedMilliseconds < 50, "Expected arithmetic start to finish under 50ms, but took " + sw.ElapsedMilliseconds + "ms");
            Assert.Equal(new DateTimeOffset(2027, 6, 1, 14, 0, 0, TimeSpan.Zero), occurrences[0]);
        }
        /// <summary>Proves a biweekly rule across a year boundary returns the correct first occurrence (2027-01-04 14:00Z).</summary>
        [Fact]
        public void Take_BiweeklyAcrossYearBoundary_ReturnsJan4()
        {
            TimeZoneInfo ny = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
            RecurrenceRule rule = new RecurrenceRule(
                new DateTime(2026, 12, 21, 9, 0, 0, DateTimeKind.Unspecified),
                ny,
                RecurrenceFrequency.Weekly,
                2);

            DateTimeOffset after = new DateTimeOffset(2026, 12, 22, 0, 0, 0, TimeSpan.Zero);
            IReadOnlyList<DateTimeOffset> occurrences = RecurrenceCalculator.Take(rule, after, 1);

            Assert.Single(occurrences);
            Assert.Equal(new DateTimeOffset(2027, 1, 4, 14, 0, 0, TimeSpan.Zero), occurrences[0]);
        }

        /// <summary>Proves Take throws when count exceeds MaxOccurrences.</summary>
        [Fact]
        public void Take_CountAboveMax_Throws()
        {
            TimeZoneInfo ny = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
            RecurrenceRule rule = new RecurrenceRule(
                new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Unspecified),
                ny,
                RecurrenceFrequency.Daily,
                1);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                RecurrenceCalculator.Take(rule, DateTimeOffset.UtcNow, RecurrenceCalculator.MaxOccurrences + 1));
        }

        /// <summary>Proves monthly 31st clamps to Feb 28 then returns to Mar 31.</summary>
        [Fact]
        public void Take_Monthly31st_ClampsFebruaryAndReturnsToMarch31()
        {
            TimeZoneInfo ny = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
            RecurrenceRule rule = new RecurrenceRule(
                new DateTime(2027, 1, 31, 10, 0, 0, DateTimeKind.Unspecified),
                ny,
                RecurrenceFrequency.Monthly,
                1);

            DateTimeOffset after = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
            IReadOnlyList<DateTimeOffset> occurrences = RecurrenceCalculator.Take(rule, after, 3);

            AssertMonthEnds(occurrences);
        }

        /// <summary>Proves monthly 31st in leap year clamps to Feb 29.</summary>
        [Fact]
        public void Take_Monthly31st_LeapYearFebruary29()
        {
            TimeZoneInfo ny = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
            RecurrenceRule rule = new RecurrenceRule(
                new DateTime(2028, 1, 31, 10, 0, 0, DateTimeKind.Unspecified),
                ny,
                RecurrenceFrequency.Monthly,
                1);

            DateTimeOffset after = new DateTimeOffset(2028, 1, 1, 0, 0, 0, TimeSpan.Zero);
            IReadOnlyList<DateTimeOffset> occurrences = RecurrenceCalculator.Take(rule, after, 2);

            Assert.Equal(2, occurrences.Count);
            Assert.Equal(new DateTimeOffset(2028, 1, 31, 15, 0, 0, TimeSpan.Zero), occurrences[0]);
            Assert.Equal(new DateTimeOffset(2028, 2, 29, 15, 0, 0, TimeSpan.Zero), occurrences[1]);
        }
        /// <summary>Asserts that the occurrences are the first three month ends of 2027 at the expected UTC times.</summary>
        /// <param name="occurrences">The occurrences to check.</param>
        private static void AssertMonthEnds(IReadOnlyList<DateTimeOffset> occurrences)
        {
            Assert.Equal(3, occurrences.Count);
            Assert.Equal(new DateTimeOffset(2027, 1, 31, 15, 0, 0, TimeSpan.Zero), occurrences[0]);
            Assert.Equal(new DateTimeOffset(2027, 2, 28, 15, 0, 0, TimeSpan.Zero), occurrences[1]);
            Assert.Equal(new DateTimeOffset(2027, 3, 31, 14, 0, 0, TimeSpan.Zero), occurrences[2]);
        }

    }
}