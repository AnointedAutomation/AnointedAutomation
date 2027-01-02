// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Tests for explicit-format date parsing and the time zone it applies.</summary>
    public sealed class ExportDateTimeFormatPathTests
    {
        /// <summary>Proves a wall-time format is read in the column's declared zone, not in the host zone.</summary>
        [Fact]
        public void FormatPath_WallTime_UsesDeclaredTimeZoneNotHost()
        {
            DateTimeOffset parsed = ParseFormat("yyyy-MM-dd", "America/New_York", "2024-01-20");

            Assert.Equal(TimeSpan.FromHours(-5), parsed.Offset);
            Assert.Equal(new DateTime(2024, 1, 20, 5, 0, 0, DateTimeKind.Utc), parsed.UtcDateTime);
        }

        /// <summary>Proves an offset-bearing format is read as the absolute instant it carries, not as local wall time.</summary>
        [Fact]
        public void FormatPath_OffsetBearing_UsesAbsoluteInstant()
        {
            DateTimeOffset parsed = ParseFormat("yyyy-MM-ddTHH:mm:ssZ", "America/New_York", "2024-01-15T12:00:00Z");

            Assert.Equal(TimeSpan.Zero, parsed.Offset);
            Assert.Equal(new DateTime(2024, 1, 15, 12, 0, 0, DateTimeKind.Utc), parsed.UtcDateTime);
        }

        /// <summary>Proves the shipped processor payout format maps to the UTC instant declared by its column.</summary>
        [Fact]
        public void ShippedProcessorPayouts_FormatPath_UsesDeclaredUtcZone()
        {
            ExportColumnMap map = ExportColumnMapLoader.LoadFile(ColumnMapLocator.Find("processor-payouts.json"));
            ExportSourceReadResult result = new ExportCsvReader(map).Read(BuildCsv(
                "ProcessorId,PayoutId,Currency,PayoutAmount,PayoutDate,CardNumber,FeeId,FeeAmount,RefundId,RefundAmount",
                "P-100", "P-9001", "USD", "1000.50", "2024-01-15T12:00:00Z", "", "", "", "", ""));

            Assert.Equal(ExportRecordKind.Payout, result.Records[0].Kind);
            Assert.Equal(TimeSpan.Zero, result.Records[0].Date!.Value.Offset);
            Assert.Equal(new DateTime(2024, 1, 15, 12, 0, 0, DateTimeKind.Utc), result.Records[0].Date!.Value.UtcDateTime);
        }

        /// <summary>Proves the shipped ledger format maps a date-only value to midnight UTC.</summary>
        [Fact]
        public void ShippedLedgerInvoices_FormatPath_UsesDeclaredUtcZone()
        {
            ExportColumnMap map = ExportColumnMapLoader.LoadFile(ColumnMapLocator.Find("ledger-invoices.json"));
            ExportSourceReadResult result = new ExportCsvReader(map).Read(BuildCsv(
                "InvoiceId,InvoiceDate,Currency,InvoiceTotal", "INV-1", "2024-01-20", "USD", "250.00"));

            Assert.Equal(ExportRecordKind.Invoice, result.Records[0].Kind);
            Assert.Equal(TimeSpan.Zero, result.Records[0].Date!.Value.Offset);
            Assert.Equal(new DateTime(2024, 1, 20, 0, 0, 0, DateTimeKind.Utc), result.Records[0].Date!.Value.UtcDateTime);
        }

        /// <summary>Proves the reader applies a non-UTC column zone to the shipped ledger wall-time format.</summary>
        [Fact]
        public void ShippedLedgerFormat_UsesDeclaredNonUtcZone()
        {
            ExportColumnMap map = MapWithDateColumn("America/New_York", "yyyy-MM-dd");
            ExportSourceReadResult result = new ExportCsvReader(map).Read(BuildCsv("Id,When", "INV-1", "2024-01-20"));

            Assert.Equal(TimeSpan.FromHours(-5), result.Records[0].Date!.Value.Offset);
            Assert.Equal(new DateTime(2024, 1, 20, 5, 0, 0, DateTimeKind.Utc), result.Records[0].Date!.Value.UtcDateTime);
        }

        /// <summary>Builds a one-date-column map with the given format and time zone.</summary>
        private static ExportColumnMap MapWithDateColumn(string timeZone, string format)
        {
            string json =
                "{\"name\":\"test\",\"version\":\"1\",\"source\":\"Test\",\"columns\":[" +
                "{\"name\":\"Id\",\"record\":\"Payout\",\"property\":\"RecordId\",\"required\":true}," +
                "{\"name\":\"When\",\"record\":\"Payout\",\"property\":\"Date\",\"required\":true,\"timeZone\":\"" + timeZone + "\",\"format\":\"" + format + "\"}" +
                "]}";
            return ExportColumnMapLoader.Load(json);
        }

        /// <summary>Parses one value through the format path with a pinned time zone.</summary>
        private static DateTimeOffset ParseFormat(string format, string timeZoneId, string value)
        {
            ExportColumn column = new ExportColumn("When", ExportRecordKind.Payout, "Date", true, false, timeZoneId, format);
            TimeZoneInfo timeZone = ExportDateTime.ResolveTimeZone(timeZoneId);
            return ExportDateTime.Parse(column, value, 1, timeZone);
        }

        /// <summary>Builds CSV text from one row of cells.</summary>
        private static StringReader BuildCsv(string header, params string[] cells)
        {
            return new StringReader(header + "\r\n" + string.Join(",", cells) + "\r\n");
        }
    }
}
