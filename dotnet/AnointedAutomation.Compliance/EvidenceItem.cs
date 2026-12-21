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
        /// The kind of evidence, for example a configuration file or a workflow.
        /// </summary>
        [JsonProperty("kind")]
        public string Kind { get; set; } = string.Empty;

        /// <summary>
        /// What the evidence shows.
        /// </summary>
        [JsonProperty("description")]
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// The repository relative path of the file, or null when the evidence is not a file.
        /// </summary>
        [JsonProperty("filePath")]
        public string? FilePath { get; set; }

        /// <summary>
        /// The one based line number, or 0 for the whole file.
        /// </summary>
        [JsonProperty("line")]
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
