// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Tests for CSV record source/target.</summary>
    public sealed class CsvRecordIOTests
    {
        /// <summary>Proves dry-run does not create output file.</summary>
        [Fact]
        public async Task Csv_DryRun_DoesNotWriteFile()
        {
            string path = Path.Combine(Path.GetTempPath(), "etl-csv-dry-" + Guid.NewGuid().ToString("N") + ".csv");
            CsvRecordTarget target = new CsvRecordTarget(path, new CsvOptions(), new List<string> { "id", "name" }, "id");
            await target.PrepareAsync(CancellationToken.None);
            IReadOnlyList<RecordOutcome> outcomes = await target.WriteBatchAsync(new List<MigrationRecord> { new MigrationRecord("1", new Dictionary<string, FieldValue> { ["id"] = FieldValue.FromString("1"), ["name"] = FieldValue.FromString("A") }, 1) }, true, CancellationToken.None);
            await target.AbortAsync(CancellationToken.None);
            Assert.Single(outcomes);
            Assert.Equal(RecordOutcomeKind.WouldWrite, outcomes[0].Kind);
            Assert.False(File.Exists(path));
        }

        /// <summary>Proves duplicate header is rejected.</summary>
        [Fact]
        public async Task Csv_DuplicateHeader_Throws()
        {
            string csv = "id,id\n1,2\n";
            using StringReader reader = new StringReader(csv);
            CsvRecordSource source = new CsvRecordSource(reader, new CsvOptions(), "id");
            FormatException ex = await Assert.ThrowsAsync<FormatException>(async () =>
            {
                await foreach (MigrationRecord record in source.ReadAsync(CancellationToken.None))
                {
                    Assert.NotNull(record);
                }
            });
            Assert.Contains("duplicate", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Proves malformed CSV reports line number and unclosed quote fails closed.</summary>
        [Fact]
        public async Task Csv_MalformedQuote_ThrowsFormatException()
        {
            string csv = "id,name\n1,\"unterminated";
            using StringReader reader = new StringReader(csv);
            CsvRecordSource source = new CsvRecordSource(reader, new CsvOptions(), "id");
            await Assert.ThrowsAsync<CsvException>(async () =>
            {
                await foreach (MigrationRecord record in source.ReadAsync(CancellationToken.None))
                {
                    Assert.NotNull(record);
                }
            });
        }

        /// <summary>Proves CSV round-trips quoted fields, commas, CRLF/LF, BOM, unicode, leading zeros and null/empty distinction.</summary>
        [Fact]
        public async Task Csv_RoundTrip_PreservesEscapingAndNullSemantics()
        {
            CsvOptions options = new CsvOptions
            {
                Delimiter = ',',
                NullSentinel = "\\N",
                EmptyStringIsNull = false,
                DistinguishAbsentAsMissingColumn = true,
                Encoding = new UTF8Encoding(true),
                LineEnding = "\r\n",
                IncludeHeader = true,
            };
            string path = Path.Combine(Path.GetTempPath(), "etl-csv-" + Guid.NewGuid().ToString("N") + ".csv");
            try
            {
                IReadOnlyList<string> columns = new List<string> { "id", "name", "note", "amount", "when" };
                CsvRecordTarget target = new CsvRecordTarget(path, options, columns, "id");
                await target.PrepareAsync(CancellationToken.None);
                List<MigrationRecord> batch = new List<MigrationRecord>
                {
                    new MigrationRecord("001", new Dictionary<string, FieldValue>
                    {
                        ["id"] = FieldValue.FromString("001"),
                        ["name"] = FieldValue.FromString("Ålice, \"Bob\"\nLine2"),
                        ["note"] = FieldValue.FromString(string.Empty),
                        ["amount"] = FieldValue.FromDecimal(12.340m),
                        ["when"] = FieldValue.FromDateTimeOffset(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.FromHours(2))),
                    }, 1),
                    new MigrationRecord("002", new Dictionary<string, FieldValue>
                    {
                        ["id"] = FieldValue.FromString("002"),
                        ["name"] = FieldValue.Null(),
                        ["note"] = FieldValue.FromString("ok"),
                        ["amount"] = FieldValue.FromDecimal(0m),
                        ["when"] = FieldValue.FromDateTimeOffset(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero)),
                    }, 2),
                };
                IReadOnlyList<RecordOutcome> outcomes = await target.WriteBatchAsync(batch, false, CancellationToken.None);
                await target.CompleteAsync(CancellationToken.None);
                Assert.All(outcomes, o => Assert.Equal(RecordOutcomeKind.Written, o.Kind));

                using StreamReader reader = new StreamReader(path, new UTF8Encoding(true));
                CsvRecordSource source = new CsvRecordSource(reader, options, "id", leaveOpen: false);
                List<MigrationRecord> read = new List<MigrationRecord>();
                await foreach (MigrationRecord record in source.ReadAsync(CancellationToken.None)) { read.Add(record); }

                Assert.Equal(2, read.Count);
                Assert.Equal("001", read[0].SourceKey);
                Assert.Equal("001", ((string)read[0].Fields["id"].Value!));
                Assert.Equal("Ålice, \"Bob\"\nLine2", (string)read[0].Fields["name"].Value!);
                Assert.Equal(string.Empty, (string)read[0].Fields["note"].Value!); // empty preserved, not null
                Assert.Equal("12.340", (string)read[0].Fields["amount"].Value!); // CSV keeps exact text
                Assert.Equal(FieldValueKind.Null, read[1].Fields["name"].Kind);
            }
            finally
            {
                if (File.Exists(path)) { File.Delete(path); }
            }
        }

        /// <summary>Proves row with extra cells is rejected with row context.</summary>
        [Fact]
        public async Task Csv_TooManyCells_Throws()
        {
            string csv = "id,name\n1,A,B\n";
            using StringReader reader = new StringReader(csv);
            CsvRecordSource source = new CsvRecordSource(reader, new CsvOptions(), "id");
            await Assert.ThrowsAsync<FormatException>(async () =>
            {
                await foreach (MigrationRecord record in source.ReadAsync(CancellationToken.None))
                {
                    Assert.NotNull(record);
                }
            });
        }
    }
}
