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

    /// <summary>One count in the machine-readable health summary.</summary>
    public sealed class DataHealthFindingCount
    {
        /// <summary>Creates a finding count.</summary>
        /// <param name="kind">Finding category.</param>
        /// <param name="field">Field or key.</param>
        /// <param name="ruleId">Stable rule id.</param>
        /// <param name="count">Count.</param>
        public DataHealthFindingCount(DataHealthFindingKind kind, string field, string ruleId, int count)
        {
            if (kind == DataHealthFindingKind.Unknown) { throw new ArgumentException("The finding kind must be specified.", nameof(kind)); }
            if (count < 0) { throw new ArgumentOutOfRangeException(nameof(count), "The finding count must not be negative."); }
            Count = count;
            Field = field;
            Kind = kind;
            RuleId = ruleId;
        }

        /// <summary>Gets the count.</summary>
        [JsonPropertyOrder(3)]
        public int Count { get; }

        /// <summary>Gets the field or key.</summary>
        [JsonPropertyOrder(1)]
        public string Field { get; }

        /// <summary>Gets the finding category.</summary>
        [JsonPropertyOrder(0)]
        public DataHealthFindingKind Kind { get; }

        /// <summary>Gets the stable rule id.</summary>
        [JsonPropertyOrder(2)]
        public string RuleId { get; }
    }

}
