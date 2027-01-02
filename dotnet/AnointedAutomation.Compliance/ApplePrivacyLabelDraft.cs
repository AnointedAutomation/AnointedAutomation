// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;

namespace AnointedAutomation.Compliance
{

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
}
