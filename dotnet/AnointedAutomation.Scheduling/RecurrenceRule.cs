// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Scheduling
{
    /// <summary>
    /// A recurrence definition: an anchor local date-time, a time zone, a frequency and a positive interval.
    /// Occurrence k is always computed from the anchor (never by adding to the previous occurrence), so month-end
    /// dates never drift.
    /// </summary>
    public sealed class RecurrenceRule
    {

        /// <summary>
        /// Creates a rule anchored at a local date-time in a time zone.
        /// </summary>
        /// <param name="anchorLocal">The first local occurrence. Its <see cref="DateTime.Kind"/> must be <see cref="DateTimeKind.Unspecified"/>.</param>
        /// <param name="timeZone">The time zone to interpret local times in. Must not be null.</param>
        /// <param name="frequency">Daily, Weekly or Monthly.</param>
        /// <param name="interval">Must be greater than zero.</param>
        /// <exception cref="ArgumentNullException"><paramref name="timeZone"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="anchorLocal"/> kind is not <see cref="DateTimeKind.Unspecified"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="frequency"/> is not Daily, Weekly or Monthly.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is zero or negative.</exception>
        public RecurrenceRule(DateTime anchorLocal, TimeZoneInfo timeZone, RecurrenceFrequency frequency, int interval)
        {
            if (timeZone == null)
            {
                throw new ArgumentNullException(nameof(timeZone));
            }

            if (anchorLocal.Kind != DateTimeKind.Unspecified)
            {
                throw new ArgumentException(
                    "The anchor must be an Unspecified local date-time, but its Kind is " + anchorLocal.Kind + ".",
                    nameof(anchorLocal));
            }

            if (frequency == RecurrenceFrequency.Unknown || !Enum.IsDefined(typeof(RecurrenceFrequency), frequency))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(frequency),
                    frequency,
                    "The frequency must be Daily, Weekly or Monthly, but it is " + frequency + ".");
            }

            if (interval <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(interval),
                    interval,
                    "The interval must be greater than zero, but it is " + interval + ".");
            }

            AnchorLocal = anchorLocal;
            TimeZone = timeZone;
            Frequency = frequency;
            Interval = interval;
        }
        /// <summary>
        /// The first local date-time of the recurrence. Its <see cref="DateTime.Kind"/> is
        /// <see cref="DateTimeKind.Unspecified"/>.
        /// </summary>
        public DateTime AnchorLocal { get; }

        /// <summary>
        /// How far apart occurrences are: daily, weekly or monthly.
        /// </summary>
        public RecurrenceFrequency Frequency { get; }

        /// <summary>
        /// The positive number of frequency units between consecutive occurrences.
        /// </summary>
        public int Interval { get; }

        /// <summary>
        /// The IANA time zone in which the anchor and every occurrence are interpreted.
        /// </summary>
        public TimeZoneInfo TimeZone { get; }
    }
}
