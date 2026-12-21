// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Scheduling
{
    /// <summary>
    /// Internal helper that converts a local <see cref="DateTime"/> to a UTC <see cref="DateTimeOffset"/>
    /// applying the documented DST gap and overlap policies.
    /// </summary>
    internal static class LocalTimeResolver
    {
        /// <summary>
        /// Converts a local date-time to a UTC instant applying the DST gap and overlap policies.
        /// </summary>
        /// <param name="local">The local date-time (Kind must be Unspecified).</param>
        /// <param name="zone">The time zone to interpret the local time in.</param>
        /// <returns>A UTC <see cref="DateTimeOffset"/> (Offset == TimeSpan.Zero).</returns>
        /// <exception cref="ArgumentException"><paramref name="local"/> kind is not Unspecified.</exception>
        public static DateTimeOffset ToInstant(DateTime local, TimeZoneInfo zone)
        {
            if (local.Kind != DateTimeKind.Unspecified)
            {
                throw new ArgumentException(
                    "The local date-time must be Unspecified, but its Kind is " + local.Kind + ".",
                    nameof(local));
            }

            if (zone.IsInvalidTime(local))
            {
                TimeSpan gap = GetGapLength(local, zone);
                DateTime shifted = local.Add(gap);
                DateTimeOffset result = TimeZoneInfo.ConvertTimeToUtc(shifted, zone);
                return new DateTimeOffset(result.UtcDateTime, TimeSpan.Zero);
            }

            if (zone.IsAmbiguousTime(local))
            {
                TimeSpan[] offsets = zone.GetAmbiguousTimeOffsets(local);
                TimeSpan offset0 = offsets[0];
                TimeSpan offset1 = offsets[1];
                TimeSpan chosenOffset = offset0 > offset1 ? offset0 : offset1;
                DateTimeOffset result = new DateTimeOffset(local, chosenOffset).ToUniversalTime();
                return new DateTimeOffset(result.UtcDateTime, TimeSpan.Zero);
            }

            DateTimeOffset utc = TimeZoneInfo.ConvertTimeToUtc(local, zone);
            return new DateTimeOffset(utc.UtcDateTime, TimeSpan.Zero);
        }

        /// <summary>
        /// Finds the nearest valid local time from <paramref name="local"/> in the direction of <paramref name="step"/>.
        /// </summary>
        /// <param name="local">The invalid local date-time to start from.</param>
        /// <param name="zone">The time zone to check.</param>
        /// <param name="step">The one-minute step direction.</param>
        /// <returns>The nearest valid local date-time in the requested direction.</returns>
        /// <exception cref="InvalidOperationException">No valid local time was found within two days.</exception>
        private static DateTime FindValidLocal(DateTime local, TimeZoneInfo zone, TimeSpan step)
        {
            DateTime candidate = local;
            for (int i = 0; i < 2880; i++)
            {
                candidate = candidate.Add(step);
                if (!zone.IsInvalidTime(candidate))
                {
                    return candidate;
                }
            }

            throw new InvalidOperationException(
                "Could not find a valid local time near " + local.ToString("o") + " in time zone " + zone.Id + ".");
        }

        /// <summary>
        /// Determines the gap length that makes a local time invalid by comparing the zone offsets at the
        /// nearest valid local times before and after the gap.
        /// </summary>
        /// <param name="local">The local date-time that does not exist in <paramref name="zone"/>.</param>
        /// <param name="zone">The time zone that reports the local time as invalid.</param>
        /// <returns>The positive gap length.</returns>
        /// <exception cref="InvalidOperationException">The gap length cannot be determined from the zone.</exception>
        private static TimeSpan GetGapLength(DateTime local, TimeZoneInfo zone)
        {
            DateTime before = FindValidLocal(local, zone, TimeSpan.FromMinutes(-1));
            DateTime after = FindValidLocal(local, zone, TimeSpan.FromMinutes(1));
            TimeSpan gap = zone.GetUtcOffset(after) - zone.GetUtcOffset(before);
            if (gap <= TimeSpan.Zero || zone.IsInvalidTime(local.Add(gap)))
            {
                throw new InvalidOperationException(
                    "Could not determine the DST gap length for the invalid local time " + local.ToString("o") + " in time zone " + zone.Id + ".");
            }

            return gap;
        }
    }
}