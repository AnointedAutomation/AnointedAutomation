// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Scheduling;
using System;
using Xunit;

namespace AnointedAutomation.Scheduling.Tests
{
    /// <summary>Tests for constructing and validating recurrence rules.</summary>
    public class RecurrenceRuleTests
    {

        /// <summary>Proves the constructor throws when interval is negative.</summary>
        [Fact]
        public void Ctor_NegativeInterval_Throws()
        {
            TimeZoneInfo zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new RecurrenceRule(new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Unspecified), zone, RecurrenceFrequency.Daily, -1));
        }

        /// <summary>Proves the constructor throws when frequency is not a defined enum value.</summary>
        [Fact]
        public void Ctor_UndefinedFrequency_Throws()
        {
            TimeZoneInfo zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new RecurrenceRule(new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Unspecified), zone, (RecurrenceFrequency)7, 1));
        }

        /// <summary>Proves the constructor rejects the Unknown enum value (and default(RecurrenceFrequency)).</summary>
        [Fact]
        public void Ctor_UnknownFrequency_Throws()
        {
            TimeZoneInfo zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new RecurrenceRule(new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Unspecified), zone, RecurrenceFrequency.Unknown, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new RecurrenceRule(new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Unspecified), zone, default(RecurrenceFrequency), 1));
        }

        /// <summary>Proves the constructor throws when anchor has UTC kind.</summary>
        [Fact]
        public void Ctor_UtcKindAnchor_Throws()
        {
            TimeZoneInfo zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
            Assert.Throws<ArgumentException>(() =>
                new RecurrenceRule(new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Utc), zone, RecurrenceFrequency.Daily, 1));
        }
        /// <summary>Proves the constructor throws when interval is zero.</summary>
        [Fact]
        public void Ctor_ZeroInterval_Throws()
        {
            TimeZoneInfo zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new RecurrenceRule(new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Unspecified), zone, RecurrenceFrequency.Daily, 0));
        }
    }
}