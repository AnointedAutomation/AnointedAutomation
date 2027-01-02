// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{

    /// <summary>One month of account performance.</summary>
    public sealed class MonthlyPerformance
    {
        /// <summary>Creates a month.</summary>
        /// <param name="Month">The first day of the month.</param>
        /// <param name="impressions">The impressions of the month, or null when the export has none. Not negative.</param>
        /// <param name="clicks">The clicks of the month, or null when the export has none. Not negative and not above the impressions.</param>
        /// <param name="conversions">The conversions of the month, or null when the export has none. Not negative.</param>
        /// <exception cref="ArgumentException">The month is default, or a count is negative or above its cap.</exception>
        public MonthlyPerformance(DateOnly Month, long? impressions, long? clicks, decimal? conversions)
        {
            if (Month == default)
            {
                throw new ArgumentException("A month row needs a month.", nameof(Month));
            }
            ValidateClicks(impressions, clicks);
            if (conversions.HasValue && conversions.Value < 0)
            {
                throw new ArgumentException("Conversions are not negative.", nameof(conversions));
            }

            this.Month = Month;
            this.impressions = impressions;
            this.clicks = clicks;
            this.conversions = conversions;
        }

        /// <summary>The clicks of the month, or null when the export has none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public long? clicks { get; }

        /// <summary>
        /// The account click-through rate of the month, in percent, or null when the export has no impressions or no
        /// clicks. A month with zero impressions has a rate of zero.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public decimal? ClickThroughRatePercent
        {
            get
            {
                if (!this.impressions.HasValue || !this.clicks.HasValue)
                {
                    return null;
                }
                if (this.impressions.Value == 0)
                {
                    return 0m;
                }
                return (decimal)this.clicks.Value * 100m / (decimal)this.impressions.Value;
            }
        }

        /// <summary>The conversions of the month, or null when the export has none. Fractional, because attribution gives part of a conversion.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public decimal? conversions { get; }

        /// <summary>The impressions of the month, or null when the export has none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public long? impressions { get; }

        /// <summary>The first day of the month.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public DateOnly Month { get; }

        private static void ValidateClicks(long? impressions, long? clicks)
        {
            if (impressions.HasValue && impressions.Value < 0)
            {
                throw new ArgumentException("Impressions are not negative.", nameof(impressions));
            }
            if (clicks.HasValue && clicks.Value < 0)
            {
                throw new ArgumentException("Clicks are not negative.", nameof(clicks));
            }
            if (impressions.HasValue && clicks.HasValue && clicks.Value > impressions.Value)
            {
                throw new ArgumentException("Clicks cannot exceed impressions.", nameof(clicks));
            }
        }
    }
}
