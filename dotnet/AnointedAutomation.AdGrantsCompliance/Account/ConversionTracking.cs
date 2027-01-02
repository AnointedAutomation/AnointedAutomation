// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{

    /// <summary>Whether the account tracks conversions and in which category it records them.</summary>
    public sealed class ConversionTracking
    {
        /// <summary>Creates a conversion tracking record.</summary>
        /// <param name="trackingEnabled">True when the account has conversion tracking.</param>
        /// <param name="metricCategory">The conversion category. <see cref="ConversionCategory.Unknown"/> is rejected.</param>
        /// <exception cref="ArgumentException">The category is Unknown.</exception>
        public ConversionTracking(bool trackingEnabled, ConversionCategory metricCategory)
        {
            if (metricCategory == ConversionCategory.Unknown)
            {
                throw new ArgumentException("A conversion record needs a category.", nameof(metricCategory));
            }

            this.trackingEnabled = trackingEnabled;
            this.metricCategory = metricCategory;
        }

        /// <summary>The conversion category.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public ConversionCategory metricCategory { get; }

        /// <summary>True when the account has conversion tracking.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool trackingEnabled { get; }
    }
}
