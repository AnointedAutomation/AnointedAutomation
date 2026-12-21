// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Newtonsoft.Json;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// One piece of evidence that a control was checked, and where it lives.
    /// </summary>
    public sealed class EvidenceItem
    {
        /// <summary>
        /// What the evidence shows.
        /// </summary>
        [JsonProperty("description", Order = 1)]
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// The repository relative path of the file, or null when the evidence is not a file.
        /// </summary>
        [JsonProperty("filePath", Order = 2)]
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? FilePath { get; set; }

        /// <summary>
        /// The kind of evidence, for example a configuration file or a workflow.
        /// </summary>
        [JsonProperty("kind", Order = 0)]
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Kind { get; set; } = string.Empty;

        /// <summary>
        /// The one based line number, or 0 for the whole file.
        /// </summary>
        [JsonProperty("line", Order = 3)]
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int line { get; set; }

        /// <summary>
        /// Throws when the evidence has a null <see cref="Kind"/> or <see cref="Description"/>, or points at a negative
        /// line number. <see cref="FilePath"/> may stay null: evidence that is not a file has no path.
        /// </summary>
        /// <exception cref="InvalidOperationException">The evidence item is not consistent.</exception>
        public void Validate()
        {
            if (object.ReferenceEquals(Kind, null))
            {
                throw new InvalidOperationException("An evidence item has a null Kind.");
            }

            if (object.ReferenceEquals(Description, null))
            {
                throw new InvalidOperationException($"Evidence {Kind} has a null Description.");
            }

            if (line < 0)
            {
                throw new InvalidOperationException($"Evidence {Kind} has line {line}, which is negative.");
            }
        }
    }
}
