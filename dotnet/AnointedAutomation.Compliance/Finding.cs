// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Newtonsoft.Json;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// One problem a control found, with a place in the repository and how to fix it.
    /// </summary>
    public sealed class Finding
    {
        /// <summary>
        /// The repository relative path of the file, with <c>/</c> separators.
        /// </summary>
        [JsonProperty("filePath", Order = 2)]
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string FilePath { get; set; } = string.Empty;

        /// <summary>
        /// The one based line number, or 0 for the whole file.
        /// </summary>
        [JsonProperty("line", Order = 3)]
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int line { get; set; }

        /// <summary>
        /// What is wrong.
        /// </summary>
        [JsonProperty("message", Order = 1)]
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// What to change to resolve the finding.
        /// </summary>
        [JsonProperty("remediation", Order = 5)]
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string Remediation { get; set; } = string.Empty;

        /// <summary>
        /// The id of the rule that produced the finding.
        /// </summary>
        [JsonProperty("ruleId", Order = 0)]
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string RuleId { get; set; } = string.Empty;

        /// <summary>
        /// How serious the finding is.
        /// </summary>
        [JsonProperty("severity", Order = 4)]
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public FindingSeverity severity { get; set; }

        /// <summary>
        /// Throws when the finding cannot be acted on: no rule id, a null message, file path or remediation, an undefined
        /// or unknown severity, or a negative line number.
        /// </summary>
        /// <exception cref="InvalidOperationException">The finding is not consistent.</exception>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(RuleId))
            {
                throw new InvalidOperationException("A finding has no rule id.");
            }

            if (object.ReferenceEquals(Message, null))
            {
                throw new InvalidOperationException($"Finding {RuleId} has a null Message.");
            }

            if (object.ReferenceEquals(FilePath, null))
            {
                throw new InvalidOperationException($"Finding {RuleId} has a null FilePath.");
            }

            if (object.ReferenceEquals(Remediation, null))
            {
                throw new InvalidOperationException($"Finding {RuleId} has a null Remediation.");
            }

            if (!Enum.IsDefined(typeof(FindingSeverity), severity))
            {
                throw new InvalidOperationException($"Finding {RuleId} has an undefined severity {severity}.");
            }

            if (severity == FindingSeverity.Unknown)
            {
                throw new InvalidOperationException($"Finding {RuleId} has no severity.");
            }

            if (line < 0)
            {
                throw new InvalidOperationException($"Finding {RuleId} has line {line}, which is negative.");
            }
        }
    }
}
