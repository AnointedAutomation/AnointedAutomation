// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace AnointedAutomation.ETL
{
    /// <summary>Evidence for one row outcome.</summary>
    public sealed class RowResult
    {
        /// <summary>Creates a row result.</summary>
        public RowResult(string sourceId, string? targetKey, RowOutcome outcome, string reasonCode, string message, JsonObject? evidence)
        {
            if (string.IsNullOrWhiteSpace(sourceId)) { throw new ArgumentException("The source id must not be empty.", nameof(sourceId)); }
            if (outcome == RowOutcome.Unknown) { throw new ArgumentException("Row outcome must be specified.", nameof(outcome)); }
            if (string.IsNullOrWhiteSpace(reasonCode)) { throw new ArgumentException("The reason code must not be empty.", nameof(reasonCode)); }
            if (string.IsNullOrWhiteSpace(message)) { throw new ArgumentException("The message must not be empty.", nameof(message)); }

            Evidence = evidence;
            Message = message;
            Outcome = outcome;
            ReasonCode = reasonCode;
            SourceId = sourceId;
            TargetKey = targetKey;
        }

        /// <summary>Gets structured evidence without secrets/PII by default.</summary>
        [JsonPropertyOrder(5)] public JsonObject? Evidence { get; }
        /// <summary>Gets safe message.</summary>
        [JsonPropertyOrder(4)] public string Message { get; }
        /// <summary>Gets outcome.</summary>
        [JsonPropertyOrder(2)] public RowOutcome Outcome { get; }
        /// <summary>Gets reason code.</summary>
        [JsonPropertyOrder(3)] public string ReasonCode { get; }
        /// <summary>Gets source id.</summary>
        [JsonPropertyOrder(0)] public string SourceId { get; }
        /// <summary>Gets target key.</summary>
        [JsonPropertyOrder(1)] public string? TargetKey { get; }
    }
}
