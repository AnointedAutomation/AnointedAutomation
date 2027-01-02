// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace AnointedAutomation.ETL
{

    /// <summary>Checkpoint for resumable apply.</summary>
    public sealed class MigrationCheckpoint
    {
        /// <summary>Creates checkpoint.</summary>
        public MigrationCheckpoint(string planHash, string sourceFingerprint, string lastCommittedSourceId, IReadOnlyList<RowResult> rows)
        {
            if (string.IsNullOrWhiteSpace(planHash)) { throw new ArgumentException("The plan hash must not be empty.", nameof(planHash)); }
            if (string.IsNullOrWhiteSpace(sourceFingerprint)) { throw new ArgumentException("The source fingerprint must not be empty.", nameof(sourceFingerprint)); }
            if (string.IsNullOrWhiteSpace(lastCommittedSourceId)) { throw new ArgumentException("The last committed source id must not be empty.", nameof(lastCommittedSourceId)); }
            if (rows == null) { throw new ArgumentNullException(nameof(rows)); }

            List<RowResult> copy = new List<RowResult>(rows.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                RowResult row = rows[i];
                if (row == null) { throw new ArgumentException("The checkpoint rows contain a null entry.", nameof(rows)); }
                copy.Add(row);
            }

            LastCommittedSourceId = lastCommittedSourceId;
            PlanHash = planHash;
            Rows = new ReadOnlyCollection<RowResult>(copy);
            SourceFingerprint = sourceFingerprint;
        }

        /// <summary>Gets last committed source id.</summary>
        [JsonPropertyOrder(2)] public string LastCommittedSourceId { get; }
        /// <summary>Gets plan hash.</summary>
        [JsonPropertyOrder(0)] public string PlanHash { get; }
        /// <summary>Gets committed row outcomes.</summary>
        [JsonPropertyOrder(3)] public IReadOnlyList<RowResult> Rows { get; }
        /// <summary>Gets source fingerprint.</summary>
        [JsonPropertyOrder(1)] public string SourceFingerprint { get; }
    }
}
