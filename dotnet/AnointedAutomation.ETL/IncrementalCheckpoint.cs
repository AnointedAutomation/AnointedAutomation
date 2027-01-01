// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{
    /// <summary>A persisted incremental checkpoint: watermark and applied versions.</summary>
    public sealed class IncrementalCheckpoint : IncrementalCheckpointBase
    {
        /// <summary>Creates a checkpoint.</summary>
        /// <param name="planHash">Incremental plan hash.</param>
        /// <param name="sourceFingerprint">Source fingerprint.</param>
        /// <param name="watermark">High-water mark of the last fully verified window.</param>
        /// <param name="appliedVersions">Applied source id to canonical version text.</param>
        public IncrementalCheckpoint(string planHash, string sourceFingerprint, IncrementalCursor watermark, IReadOnlyDictionary<string, string> appliedVersions) : base(appliedVersions)
        {
            if (string.IsNullOrWhiteSpace(planHash))
            {
                throw new ArgumentException("The plan hash must not be empty.", nameof(planHash));
            }

            if (string.IsNullOrWhiteSpace(sourceFingerprint))
            {
                throw new ArgumentException("The source fingerprint must not be empty.", nameof(sourceFingerprint));
            }

            if (watermark == null)
            {
                throw new ArgumentNullException(nameof(watermark));
            }

            PlanHash = planHash;
            SourceFingerprint = sourceFingerprint;
            Watermark = watermark;
        }

        /// <summary>Gets the incremental plan hash.</summary>
        public string PlanHash { get; }

        /// <summary>Gets the source fingerprint.</summary>
        public string SourceFingerprint { get; }

        /// <summary>Gets the high-water mark of the last fully verified window.</summary>
        public IncrementalCursor Watermark { get; }
    }

}
