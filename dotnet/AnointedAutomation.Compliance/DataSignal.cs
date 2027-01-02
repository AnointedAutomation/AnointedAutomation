// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// One data collection signal, worded for both stores: Apple's privacy label category and Google's Data safety
    /// category for the same fact.
    /// </summary>
    internal sealed class DataSignal
    {
        /// <summary>
        /// The Apple privacy label category.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        public string AppleCategory { get; set; } = string.Empty;

        /// <summary>
        /// The Apple privacy label detail.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        public string AppleDetail { get; set; } = string.Empty;

        /// <summary>
        /// The Apple purpose, for example <c>App Functionality</c>.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        public string ApplePurpose { get; set; } = string.Empty;

        /// <summary>
        /// The Google Data safety category.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        public string GoogleCategory { get; set; } = string.Empty;

        /// <summary>
        /// The Google Data safety detail.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        public string GoogleDetail { get; set; } = string.Empty;

        /// <summary>
        /// The Google purpose, for example <c>Analytics</c>.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [Newtonsoft.Json.JsonProperty(Order = 5)]
        public string GooglePurpose { get; set; } = string.Empty;

        /// <summary>
        /// True when the data is linked to the user's identity.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [Newtonsoft.Json.JsonProperty(Order = 6)]
        public bool LinkedToUser { get; set; }

        /// <summary>
        /// True when a third-party SDK receives the data.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [Newtonsoft.Json.JsonProperty(Order = 8)]
        public bool SharedWithThirdParties { get; set; }

        /// <summary>
        /// True when the data is used for tracking.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [Newtonsoft.Json.JsonProperty(Order = 7)]
        public bool UsedForTracking { get; set; }
    }
}
