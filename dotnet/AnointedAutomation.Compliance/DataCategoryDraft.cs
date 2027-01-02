// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// One data type in an Apple privacy label or Google Data safety draft.
    /// </summary>
    public sealed class DataCategoryDraft
    {
        /// <summary>
        /// The store's own data category, for example <c>Identifiers</c> for Apple or <c>Personal info</c> for Google.
        /// </summary>
        [JsonProperty("category", Order = 0)]
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// The finer data type inside the category, for example <c>Device ID</c>.
        /// </summary>
        [JsonProperty("detail", Order = 1)]
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Detail { get; set; } = string.Empty;

        /// <summary>
        /// True when the data is linked to the user's identity.
        /// </summary>
        [JsonProperty("linkedToUser", Order = 3)]
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool linkedToUser { get; set; }

        /// <summary>
        /// The purposes the data is used for, for example <c>App Functionality</c> or <c>Analytics</c>.
        /// </summary>
        [JsonProperty("purposes", Order = 2)]
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public List<string> Purposes { get; set; } = new List<string>();

        /// <summary>
        /// True when the data leaves the app through a third-party SDK, so Google's Data safety form must mark it shared.
        /// </summary>
        [JsonProperty("sharedWithThirdParties", Order = 5)]
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public bool sharedWithThirdParties { get; set; }

        /// <summary>
        /// True when the data is used for tracking across apps or websites.
        /// </summary>
        [JsonProperty("usedForTracking", Order = 4)]
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool usedForTracking { get; set; }
    }
}
