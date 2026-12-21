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

    /// <summary>
    /// A draft of the App Store Connect App Privacy "nutrition label", generated from the data the code and its SDKs
    /// collect. It is a draft because only a person can confirm it against the app's real behaviour and submit it.
    /// </summary>
    public sealed class ApplePrivacyLabelDraft
    {
        /// <summary>
        /// The data types to declare, in stable order.
        /// </summary>
        [JsonProperty("dataCollected", Order = 1)]
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public List<DataCategoryDraft> DataCollected { get; set; } = new List<DataCategoryDraft>();

        /// <summary>
        /// The third-party SDKs found in the project.
        /// </summary>
        [JsonProperty("thirdPartySdks", Order = 3)]
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public List<string> ThirdPartySdks { get; set; } = new List<string>();

        /// <summary>
        /// True when any detected data is used for tracking, so the label must declare tracking.
        /// </summary>
        [JsonProperty("tracking", Order = 0)]
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool tracking { get; set; }

        /// <summary>
        /// The tracking domains declared in the privacy manifest, if any.
        /// </summary>
        [JsonProperty("trackingDomains", Order = 2)]
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public List<string> TrackingDomains { get; set; } = new List<string>();

        /// <summary>
        /// Renders the draft as plain text that can be pasted into an App Privacy worksheet or review notes.
        /// </summary>
        /// <returns>The draft as text.</returns>
        public string ToPasteText()
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine("App Store Connect > App Privacy > Data Types");
            text.AppendLine("Tracking: " + (tracking ? "Yes" : "No"));
            text.AppendLine("Data collected:");
            if (DataCollected.Count == 0)
            {
                text.AppendLine("- None detected. Confirm the app really collects nothing before submitting.");
            }

            foreach (DataCategoryDraft item in DataCollected)
            {
                text.Append("- ");
                text.Append(item.Category);
                text.Append(" > ");
                text.Append(item.Detail);
                text.Append(" | Purposes: ");
                text.Append(string.Join(", ", item.Purposes));
                text.Append(" | Linked to user: ");
                text.Append(item.linkedToUser ? "Yes" : "No");
                text.Append(" | Used for tracking: ");
                text.AppendLine(item.usedForTracking ? "Yes" : "No");
            }

            if (TrackingDomains.Count > 0)
            {
                text.AppendLine("Tracking domains: " + string.Join(", ", TrackingDomains));
            }

            if (ThirdPartySdks.Count > 0)
            {
                text.AppendLine("Third-party SDKs: " + string.Join(", ", ThirdPartySdks));
            }

            return text.ToString().TrimEnd();
        }
    }

    /// <summary>
    /// A draft of the Google Play Data safety form, generated from the data the code and its SDKs collect. It is a draft
    /// because only a person can confirm it and submit it in Play Console.
    /// </summary>
    public sealed class GoogleDataSafetyDraft
    {
        /// <summary>
        /// The data types the app collects, in stable order.
        /// </summary>
        [JsonProperty("dataCollected")]
        public List<DataCategoryDraft> DataCollected { get; set; } = new List<DataCategoryDraft>();

        /// <summary>
        /// The data types the app shares with third parties, in stable order.
        /// </summary>
        [JsonProperty("dataShared")]
        public List<DataCategoryDraft> DataShared { get; set; } = new List<DataCategoryDraft>();

        /// <summary>
        /// The third-party SDKs found in the project.
        /// </summary>
        [JsonProperty("thirdPartySdks")]
        public List<string> ThirdPartySdks { get; set; } = new List<string>();

        /// <summary>
        /// Renders the draft as plain text that can be pasted into a Data safety worksheet or review notes.
        /// </summary>
        /// <returns>The draft as text.</returns>
        public string ToPasteText()
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine("Play Console > App content > Data safety");
            text.AppendLine("Data collected:");
            if (DataCollected.Count == 0)
            {
                text.AppendLine("- None detected. Confirm the app really collects nothing before submitting.");
            }

            foreach (DataCategoryDraft item in DataCollected)
            {
                text.AppendLine(Format(item));
            }

            text.AppendLine("Data shared:");
            if (DataShared.Count == 0)
            {
                text.AppendLine("- None detected. Confirm no SDK shares data with its vendor before submitting.");
            }

            foreach (DataCategoryDraft item in DataShared)
            {
                text.AppendLine(Format(item));
            }

            if (ThirdPartySdks.Count > 0)
            {
                text.AppendLine("Third-party SDKs: " + string.Join(", ", ThirdPartySdks));
            }

            return text.ToString().TrimEnd();
        }

        /// <summary>
        /// Formats one data type as a paste-ready line.
        /// </summary>
        /// <param name="item">The data type to format.</param>
        /// <returns>The formatted line.</returns>
        private static string Format(DataCategoryDraft item)
        {
            return "- " + item.Category + " > " + item.Detail
                + " | Purposes: " + string.Join(", ", item.Purposes)
                + " | Linked to user: " + (item.linkedToUser ? "Yes" : "No");
        }
    }
}
