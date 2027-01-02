// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;

namespace AnointedAutomation.Compliance
{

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
