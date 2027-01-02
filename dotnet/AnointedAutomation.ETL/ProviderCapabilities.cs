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

    /// <summary>Provider capability declaration.</summary>
    public sealed class ProviderCapabilities
    {
        /// <summary>Creates capabilities.</summary>
        public ProviderCapabilities(bool canRead, bool canWrite, bool canUpsert, bool canReadBack, bool supportsTransactions)
        {
            CanRead = canRead;
            CanWrite = canWrite;
            CanUpsert = canUpsert;
            CanReadBack = canReadBack;
            SupportsTransactions = supportsTransactions;
        }

        /// <summary>Gets whether reads are supported.</summary>
        [JsonPropertyOrder(0)] public bool CanRead { get; }
        /// <summary>Gets whether readback reconciliation is supported.</summary>
        [JsonPropertyOrder(3)] public bool CanReadBack { get; }
        /// <summary>Gets whether upsert is supported.</summary>
        [JsonPropertyOrder(2)] public bool CanUpsert { get; }
        /// <summary>Gets whether writes are supported.</summary>
        [JsonPropertyOrder(1)] public bool CanWrite { get; }
        /// <summary>Gets whether atomic transactions are supported.</summary>
        [JsonPropertyOrder(4)] public bool SupportsTransactions { get; }
    }
}
