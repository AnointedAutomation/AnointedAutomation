// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Tests for JSONL source/target.</summary>
    public sealed class JsonlRecordIOTests
    {
        /// <summary>Proves invalid JSONL line reports line number.</summary>
        [Fact]
        public async Task Jsonl_InvalidLine_ThrowsWithLine()
        {
            using StringReader reader = new StringReader("{\"id\":1}\n{bad\n");
            JsonlRecordSource source = new JsonlRecordSource(reader, "id");
            List<MigrationRecord> read = new List<MigrationRecord>();
            FormatException ex = await Assert.ThrowsAsync<FormatException>(async () =>
            {
                await foreach (MigrationRecord record in source.ReadAsync(CancellationToken.None)) { read.Add(record); }
            });
            Assert.Contains("line 2", ex.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Single(read);
        }

        /// <summary>Proves JSONL preserves null/absent distinction and typed values including nested JSON.</summary>
        [Fact]
        public async Task Jsonl_RoundTrip_PreservesTypesAndNullSemantics()
        {
            string path = Path.Combine(Path.GetTempPath(), "etl-jsonl-" + Guid.NewGuid().ToString("N") + ".jsonl");
            try
            {
                JsonlRecordTarget target = new JsonlRecordTarget(path, "id");
                await target.PrepareAsync(CancellationToken.None);
                List<MigrationRecord> batch = new List<MigrationRecord>
                {
                    new MigrationRecord("1", new Dictionary<string, FieldValue>
                    {
                        ["id"] = FieldValue.FromInt64(1),
                        ["name"] = FieldValue.FromString("Ålice"),
                        ["empty"] = FieldValue.FromString(string.Empty),
                        ["n"] = FieldValue.Null(),
                        ["amount"] = FieldValue.FromDecimal(12.34m),
                        ["when"] = FieldValue.FromDateTimeOffset(new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero)),
                        ["meta"] = FieldValue.FromJson(JsonNode.Parse("{\"a\":[1,2]}")!),
                    }, 1),
                };
                IReadOnlyList<RecordOutcome> outcomes = await target.WriteBatchAsync(batch, false, CancellationToken.None);
                await target.CompleteAsync(CancellationToken.None);
                Assert.Equal(RecordOutcomeKind.Written, outcomes[0].Kind);

                using StreamReader reader = new StreamReader(path);
                JsonlRecordSource source = new JsonlRecordSource(reader, "id");
                List<MigrationRecord> read = new List<MigrationRecord>();
                await foreach (MigrationRecord record in source.ReadAsync(CancellationToken.None)) { read.Add(record); }

                Assert.Single(read);
                MigrationRecord r = read[0];
                Assert.Equal("1", r.SourceKey);
                Assert.Equal(FieldValueKind.Int64, r.Fields["id"].Kind);
                Assert.Equal(string.Empty, (string)r.Fields["empty"].Value!);
                Assert.Equal(FieldValueKind.Null, r.Fields["n"].Kind);
                Assert.False(r.Fields.ContainsKey("missing")); // absent not materialized
                Assert.Equal(FieldValueKind.Decimal, r.Fields["amount"].Kind);
                Assert.Equal(12.34m, (decimal)r.Fields["amount"].Value!);
                Assert.Equal(FieldValueKind.Json, r.Fields["meta"].Kind);
            }
            finally
            {
                if (File.Exists(path)) { File.Delete(path); }
            }
        }
    }
}
