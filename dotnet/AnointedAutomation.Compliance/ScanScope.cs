// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// What a run did not read, so no reader mistakes an audit of part of a checkout for an audit of all of it.
    /// </summary>
    public sealed class ScanScope
    {
        /// <summary>
        /// The repository relative paths the walk skipped because a glob matched, sorted. A folder ends in a slash and
        /// stands for everything under it.
        /// </summary>
        [JsonProperty("excludedPaths", Order = 1)]
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public List<string> ExcludedPaths { get; set; } = new List<string>();

        /// <summary>
        /// Every exclude glob the walk applied, defaults first.
        /// </summary>
        [JsonProperty("excludePatterns", Order = 0)]
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public List<string> ExcludePatterns { get; set; } = new List<string>();

        /// <summary>
        /// The most files one scan was allowed to read.
        /// </summary>
        [JsonProperty("maxScannedFiles", Order = 4)]
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public int maxScannedFiles { get; set; }

        /// <summary>
        /// The repository relative paths of files too large to read as text, sorted.
        /// </summary>
        [JsonProperty("oversizedFiles", Order = 2)]
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public List<string> OversizedFiles { get; set; } = new List<string>();

        /// <summary>
        /// The repository relative paths of admitted files whose text could not be read, sorted. Their checks saw empty
        /// text, so a reader must treat controls that rest on them as unproven.
        /// </summary>
        [JsonProperty("unreadableFiles", Order = 3)]
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public List<string> UnreadableFiles { get; set; } = new List<string>();

        /// <summary>
        /// Throws when a list is null or holds a null or blank entry, or the file limit is not positive.
        /// </summary>
        /// <exception cref="InvalidOperationException">The scope is not consistent.</exception>
        public void Validate()
        {
            ValidateList(ExcludePatterns, "excludePatterns");
            ValidateList(ExcludedPaths, "excludedPaths");
            ValidateList(OversizedFiles, "oversizedFiles");
            ValidateList(UnreadableFiles, "unreadableFiles");
            if (maxScannedFiles < 1)
            {
                throw new InvalidOperationException("The scan scope has maxScannedFiles " + maxScannedFiles + ", which is not positive.");
            }
        }

        /// <summary>
        /// Throws when a list is null or holds a null or blank entry.
        /// </summary>
        /// <param name="list">The list.</param>
        /// <param name="name">The JSON name, for the message.</param>
        private static void ValidateList(List<string>? list, string name)
        {
            if (list == null)
            {
                throw new InvalidOperationException("The scan scope has no " + name + " list.");
            }

            for (int i = 0; i < list.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(list[i]))
                {
                    throw new InvalidOperationException("The scan scope holds a blank " + name + " entry at index " + i + ".");
                }
            }
        }
    }
}
