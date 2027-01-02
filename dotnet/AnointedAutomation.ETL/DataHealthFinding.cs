// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.DataMigration;
using AnointedAutomation.DataQuality;
using AnointedAutomation.Matching;


namespace AnointedAutomation.ETL
{

    /// <summary>One finding count with a bounded, redacted sample of the values that produced it.</summary>
    public sealed class DataHealthFinding
    {
        /// <summary>Creates a finding.</summary>
        /// <param name="kind">Finding category.</param>
        /// <param name="field">Field or key the finding applies to.</param>
        /// <param name="ruleId">Stable rule id.</param>
        /// <param name="count">Number of records or pairs found.</param>
        /// <param name="samples">Bounded sample values; masked unless the caller explicitly opted out.</param>
        public DataHealthFinding(DataHealthFindingKind kind, string field, string ruleId, int count, IReadOnlyList<string> samples)
        {
            if (kind == DataHealthFindingKind.Unknown) { throw new ArgumentException("The finding kind must be specified.", nameof(kind)); }
            if (string.IsNullOrWhiteSpace(field)) { throw new ArgumentException("The finding field must not be empty.", nameof(field)); }
            if (string.IsNullOrWhiteSpace(ruleId)) { throw new ArgumentException("The finding rule id must not be empty.", nameof(ruleId)); }
            if (count < 0) { throw new ArgumentOutOfRangeException(nameof(count), "The finding count must not be negative."); }
            if (samples == null) { throw new ArgumentNullException(nameof(samples)); }

            List<string> copy = new List<string>(samples.Count);
            for (int i = 0; i < samples.Count; i++)
            {
                if (samples[i] == null) { throw new ArgumentException("The finding samples contain a null entry.", nameof(samples)); }
                copy.Add(samples[i]);
            }

            Count = count;
            Field = field;
            Kind = kind;
            RuleId = ruleId;
            Samples = copy.AsReadOnly();
        }

        /// <summary>Gets the number of records or pairs found.</summary>
        [JsonPropertyOrder(3)]
        public int Count { get; }

        /// <summary>Gets the field or key the finding applies to.</summary>
        [JsonPropertyOrder(1)]
        public string Field { get; }

        /// <summary>Gets the finding category.</summary>
        [JsonPropertyOrder(0)]
        public DataHealthFindingKind Kind { get; }

        /// <summary>Gets the stable rule id.</summary>
        [JsonPropertyOrder(2)]
        public string RuleId { get; }

        /// <summary>Gets the bounded sample; values are masked unless the caller explicitly opted out.</summary>
        [JsonPropertyOrder(4)]
        public IReadOnlyList<string> Samples { get; }
    }

}
