// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using AnointedAutomation.DataMapper;

namespace AnointedAutomation.ETL
{

    /// <summary>A typed source record with stable identity.</summary>
    public sealed class SourceRecord
    {
        /// <summary>Creates a source record.</summary>
        /// <param name="sourceId">Stable source identity.</param>
        /// <param name="data">Record payload; null is not a valid record body.</param>
        public SourceRecord(string sourceId, JsonObject data)
        {
            if (string.IsNullOrWhiteSpace(sourceId))
            {
                throw new ArgumentException("The source id must not be empty.", nameof(sourceId));
            }

            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            SourceId = sourceId;
            Data = data;
        }

        /// <summary>Gets the payload.</summary>
        [JsonPropertyOrder(1)]
        public JsonObject Data { get; }

        /// <summary>Gets the stable source identity.</summary>
        [JsonPropertyOrder(0)]
        public string SourceId { get; }
    }
}
