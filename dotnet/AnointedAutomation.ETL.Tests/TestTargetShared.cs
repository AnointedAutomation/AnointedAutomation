// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Shared in-memory test target adapter used by ETL tests.</summary>
    public sealed class TestTarget : ITargetAdapter
    {
        private readonly List<string> missingReadbackKeys = new List<string>();
        private readonly string name;
        private readonly Dictionary<string, JsonObject> stored = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
        private readonly List<string> writeOrder = new List<string>();

        public bool ApplyOnUnknown { get; set; }
        public bool CanReadBackValue { get; set; } = true;
        public bool CanUpsertValue { get; set; } = true;
        public ProviderCapabilities Capabilities { get { return new ProviderCapabilities(true, true, CanUpsertValue, CanReadBackValue, false); } }
        public int FailOnWriteCount { get; set; } = -1;
        public int MaxBufferedBatch { get; set; }
        public IReadOnlyList<string> MissingReadbackKeys => missingReadbackKeys;
        public string Name { get { return name; } }
        public Dictionary<string, JsonObject> Stored => stored;
        public int UnknownOnWriteCount { get; set; } = -1;
        public int Writes { get; private set; }
        public IReadOnlyList<string> WriteOrder => writeOrder;

        /// <summary>Creates a test target.</summary>
        /// <param name="name">The adapter name (reported in manifests).</param>
        public TestTarget(string name = "test-target")
        {
            this.name = name;
        }

        public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(new DataSchema("dst", new FieldSchema[]
            {
                new FieldSchema("id", FieldType.String, true, null),
                new FieldSchema("name", FieldType.String, false, null),
            }));
        }

        public Task<JsonObject?> FindByKeyAsync(string targetKey, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (missingReadbackKeys.Contains(targetKey)) { return Task.FromResult<JsonObject?>(null); }
            JsonObject? value;
            stored.TryGetValue(targetKey, out value);
            return Task.FromResult<JsonObject?>(value == null ? null : (JsonObject)value.DeepClone());
        }

        public Task<WriteReceipt> WriteAsync(string targetKey, JsonObject row, ApplyMode mode, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Writes++;
            MaxBufferedBatch = Math.Max(MaxBufferedBatch, 1);
            if (Writes == FailOnWriteCount) { return Task.FromResult(new WriteReceipt(WriteStatus.Failed, "Injected failure.")); }
            if (Writes == UnknownOnWriteCount)
            {
                if (ApplyOnUnknown) { stored[targetKey] = (JsonObject)row.DeepClone(); }
                return Task.FromResult(new WriteReceipt(WriteStatus.UnknownOutcome, "Injected unknown outcome."));
            }
            if (mode == ApplyMode.Insert && stored.ContainsKey(targetKey)) { return Task.FromResult(new WriteReceipt(WriteStatus.Failed, "Key exists.")); }
            stored[targetKey] = (JsonObject)row.DeepClone();
            writeOrder.Add(targetKey);
            return Task.FromResult(new WriteReceipt(WriteStatus.Applied, "Applied."));
        }
    }
}
