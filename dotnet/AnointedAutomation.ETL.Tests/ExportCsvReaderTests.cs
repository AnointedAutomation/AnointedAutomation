// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Tests for the file-based export source readers.</summary>
    public sealed class ExportCsvReaderTests
    {
        /// <summary>Proves the processor payout fixture parses to neutral records with exact totals per currency and the card column dropped.</summary>
        [Fact]
        public void ProcessorPayouts_ParsesToNeutralRecordsWithExactTotalsPerCurrency()
        {
            string csv = BuildCsv(
                new string[] { "ProcessorId", "PayoutId", "Currency", "PayoutAmount", "PayoutDate", "CardNumber", "FeeId", "FeeAmount", "RefundId", "RefundAmount" },
                new string[] { "P-100", "P-9001", "USD", "1000.50", "2024-01-15T12:00:00Z", "4111 1111 1111 1111", "", "", "", "" },
                new string[] { "P-100", "P-9002", "USD", "-25.00", "2024-01-15T12:00:00Z", "", "F-1", "-10.00", "", "" },
                new string[] { "P-100", "P-9003", "EUR", "50.00", "2024-01-16T08:30:00Z", "", "", "", "R-1", "-5.00" });
            ExportColumnMap map = ExportColumnMapLoader.LoadFile(ColumnMapLocator.Find("processor-payouts.json"));
            ExportCsvReader reader = new ExportCsvReader(map);
            ExportSourceReadResult result = reader.Read(new StringReader(csv));

            Assert.Equal(5, result.Records.Count);
            Assert.Equal(ExportRecordKind.Payout, result.Records[0].Kind);
            Assert.Equal(ExportRecordKind.Payout, result.Records[1].Kind);
            Assert.Equal(ExportRecordKind.Fee, result.Records[2].Kind);
            Assert.Equal(ExportRecordKind.Payout, result.Records[3].Kind);
            Assert.Equal(ExportRecordKind.Refund, result.Records[4].Kind);
            Assert.Equal(965.50m, TotalForCurrency(result.Records, "USD"));
            Assert.Equal(45.00m, TotalForCurrency(result.Records, "EUR"));
            Assert.All(result.Records, record => Assert.NotNull(record.Currency));
            Assert.All(result.Records, record => Assert.NotNull(record.Date));
            Assert.All(result.Records, record => Assert.NotNull(record.ProviderId));
            Assert.Single(result.DroppedColumns);
            Assert.Equal("CardNumber", result.DroppedColumns[0]);
            Assert.DoesNotContain("4111 1111 1111 1111", AllStringValues(result.Records));
        }

        /// <summary>Proves the bank statement fixture parses with explicit time zone handling and the account number dropped.</summary>
        [Fact]
        public void BankStatement_ParsesWithTimeZoneHandlingAndDroppedAccountNumber()
        {
            string csv = BuildCsv(
                new string[] { "Date", "AccountId", "Currency", "Amount", "Description", "AccountNumber" },
                new string[] { "2024-01-15 09:30:00", "ACC-1", "USD", "1500.00", "Deposit to operating", "1234 5678" },
                new string[] { "2024-01-16 14:05:00", "ACC-1", "USD", "-300.00", "Withdrawal", "1234 5678" },
                new string[] { "2024-07-01T12:00:00Z", "ACC-1", "EUR", "75.25", "Interest", "" });
            ExportColumnMap map = ExportColumnMapLoader.LoadFile(ColumnMapLocator.Find("bank-statements.json"));
            ExportCsvReader reader = new ExportCsvReader(map);
            ExportSourceReadResult result = reader.Read(new StringReader(csv));

            Assert.Equal(3, result.Records.Count);
            Assert.All(result.Records, delegate (ExportRecord record) { Assert.Equal(ExportRecordKind.Deposit, record.Kind); });
            Assert.Equal(TimeSpan.FromHours(-5), result.Records[0].Date!.Value.Offset);
            Assert.Equal(TimeSpan.Zero, result.Records[2].Date!.Value.Offset);
            Assert.Equal(1200.00m, TotalForCurrency(result.Records, "USD"));
            Assert.Equal(75.25m, TotalForCurrency(result.Records, "EUR"));
            Assert.Single(result.DroppedColumns);
            Assert.Equal("AccountNumber", result.DroppedColumns[0]);
            Assert.DoesNotContain("1234 5678", AllStringValues(result.Records));
        }

        /// <summary>Proves the ledger invoice fixture parses to invoice records with exact totals per currency.</summary>
        [Fact]
        public void LedgerInvoices_ParsesToInvoiceRecordsWithExactTotalsPerCurrency()
        {
            string csv = BuildCsv(
                new string[] { "InvoiceId", "InvoiceDate", "Currency", "InvoiceTotal" },
                new string[] { "INV-1", "2024-01-20", "USD", "250.00" },
                new string[] { "INV-2", "2024-01-21", "EUR", "-25.00" });
            ExportColumnMap map = ExportColumnMapLoader.LoadFile(ColumnMapLocator.Find("ledger-invoices.json"));
            ExportCsvReader reader = new ExportCsvReader(map);
            ExportSourceReadResult result = reader.Read(new StringReader(csv));

            Assert.Equal(2, result.Records.Count);
            Assert.All(result.Records, delegate (ExportRecord record) { Assert.Equal(ExportRecordKind.Invoice, record.Kind); });
            Assert.Equal(250.00m, TotalForCurrency(result.Records, "USD"));
            Assert.Equal(-25.00m, TotalForCurrency(result.Records, "EUR"));
            Assert.Empty(result.DroppedColumns);
        }

        /// <summary>Proves a changed or missing column fails with the column named.</summary>
        [Fact]
        public void ProcessorPayouts_RejectsChangedColumnWithColumnName()
        {
            string csv = BuildCsv(
                new string[] { "ProcessorId", "PayoutID", "Currency", "PayoutAmount", "PayoutDate", "CardNumber", "FeeId", "FeeAmount", "RefundId", "RefundAmount" },
                new string[] { "P-100", "P-9001", "USD", "1000.50", "2024-01-15T12:00:00Z", "", "", "", "", "" });
            ExportColumnMap map = ExportColumnMapLoader.LoadFile(ColumnMapLocator.Find("processor-payouts.json"));

            ExportColumnException exception = Assert.Throws<ExportColumnException>(() => new ExportCsvReader(map).Read(new StringReader(csv)));

            Assert.Contains("PayoutID", exception.Message);
        }

        /// <summary>Proves a missing column fails with the column named.</summary>
        [Fact]
        public void ProcessorPayouts_RejectsMissingColumnWithColumnName()
        {
            string csv = BuildCsv(
                new string[] { "ProcessorId", "PayoutId", "Currency", "PayoutAmount", "PayoutDate", "CardNumber", "FeeId", "FeeAmount", "RefundId" },
                new string[] { "P-100", "P-9001", "USD", "1000.50", "2024-01-15T12:00:00Z", "", "", "", "" });
            ExportColumnMap map = ExportColumnMapLoader.LoadFile(ColumnMapLocator.Find("processor-payouts.json"));

            ExportColumnException exception = Assert.Throws<ExportColumnException>(() => new ExportCsvReader(map).Read(new StringReader(csv)));

            Assert.Contains("RefundAmount", exception.Message);
        }

        /// <summary>Proves an unknown column in the file fails with the column named.</summary>
        [Fact]
        public void ProcessorPayouts_RejectsUnknownColumnWithColumnName()
        {
            string csv = BuildCsv(
                new string[] { "ProcessorId", "PayoutId", "Currency", "PayoutAmount", "PayoutDate", "CardNumber", "FeeId", "FeeAmount", "RefundId", "RefundAmount", "Foo" },
                new string[] { "P-100", "P-9001", "USD", "1000.50", "2024-01-15T12:00:00Z", "", "", "", "", "", "" });
            ExportColumnMap map = ExportColumnMapLoader.LoadFile(ColumnMapLocator.Find("processor-payouts.json"));

            ExportColumnException exception = Assert.Throws<ExportColumnException>(() => new ExportCsvReader(map).Read(new StringReader(csv)));

            Assert.Contains("Foo", exception.Message);
        }

        /// <summary>Proves a non-decimal amount fails with the column named.</summary>
        [Fact]
        public void ProcessorPayouts_RejectsNonDecimalAmountWithColumnName()
        {
            string csv = BuildCsv(
                new string[] { "ProcessorId", "PayoutId", "Currency", "PayoutAmount", "PayoutDate", "CardNumber", "FeeId", "FeeAmount", "RefundId", "RefundAmount" },
                new string[] { "P-100", "P-9001", "USD", "lots", "2024-01-15T12:00:00Z", "", "", "", "", "" });
            ExportColumnMap map = ExportColumnMapLoader.LoadFile(ColumnMapLocator.Find("processor-payouts.json"));

            ExportColumnException exception = Assert.Throws<ExportColumnException>(() => new ExportCsvReader(map).Read(new StringReader(csv)));

            Assert.Contains("PayoutAmount", exception.Message);
            Assert.Contains("row 2", exception.Message);
            Assert.DoesNotContain("lots", exception.Message);
        }

        /// <summary>Proves a non-date value fails with the column named.</summary>
        [Fact]
        public void ProcessorPayouts_RejectsNonDateValueWithColumnName()
        {
            string csv = BuildCsv(
                new string[] { "ProcessorId", "PayoutId", "Currency", "PayoutAmount", "PayoutDate", "CardNumber", "FeeId", "FeeAmount", "RefundId", "RefundAmount" },
                new string[] { "P-100", "P-9001", "USD", "1000.50", "not a date", "", "", "", "", "" });
            ExportColumnMap map = ExportColumnMapLoader.LoadFile(ColumnMapLocator.Find("processor-payouts.json"));

            ExportColumnException exception = Assert.Throws<ExportColumnException>(() => new ExportCsvReader(map).Read(new StringReader(csv)));

            Assert.Contains("PayoutDate", exception.Message);
        }

        /// <summary>Proves a required column with an empty value fails on its row.</summary>
        [Fact]
        public void ProcessorPayouts_RejectsEmptyRequiredValueOnItsRow()
        {
            string csv = BuildCsv(
                new string[] { "ProcessorId", "PayoutId", "Currency", "PayoutAmount", "PayoutDate", "CardNumber", "FeeId", "FeeAmount", "RefundId", "RefundAmount" },
                new string[] { "P-100", "P-9001", "USD", "1000.50", "2024-01-15T12:00:00Z", "", "", "", "", "" },
                new string[] { "P-100", "", "USD", "-25.00", "2024-01-15T12:00:00Z", "", "", "", "", "" });
            ExportColumnMap map = ExportColumnMapLoader.LoadFile(ColumnMapLocator.Find("processor-payouts.json"));

            ExportColumnException exception = Assert.Throws<ExportColumnException>(() => new ExportCsvReader(map).Read(new StringReader(csv)));

            Assert.Contains("PayoutId", exception.Message);
            Assert.Contains("row 3", exception.Message);
        }

        /// <summary>Proves the async reader maps the processor payout fixture the same way as the sync reader.</summary>
        [Fact]
        public async Task ProcessorPayouts_ReadAsync_MapsRecordsLikeSyncReader()
        {
            string csv = BuildCsv(
                new string[] { "ProcessorId", "PayoutId", "Currency", "PayoutAmount", "PayoutDate", "CardNumber", "FeeId", "FeeAmount", "RefundId", "RefundAmount" },
                new string[] { "P-100", "P-9001", "USD", "1000.50", "2024-01-15T12:00:00Z", "", "", "", "", "" });
            ExportColumnMap map = ExportColumnMapLoader.LoadFile(ColumnMapLocator.Find("processor-payouts.json"));
            ExportCsvReader reader = new ExportCsvReader(map);
            ExportSourceReadResult result = await reader.ReadAsync(new StringReader(csv));

            Assert.Single(result.Records);
            Assert.Equal(ExportRecordKind.Payout, result.Records[0].Kind);
            Assert.Equal(1000.50m, result.Records[0].Amount);
        }

        /// <summary>Proves a fee id with an empty fee amount fails closed on the row instead of emitting zero.</summary>
        [Fact]
        public void ProcessorPayouts_FeeWithEmptyAmountFailsClosedWithColumnAndRow()
        {
            string csv = BuildCsv(
                new string[] { "ProcessorId", "PayoutId", "Currency", "PayoutAmount", "PayoutDate", "CardNumber", "FeeId", "FeeAmount", "RefundId", "RefundAmount" },
                new string[] { "P-100", "P-9001", "USD", "1000.50", "2024-01-15T12:00:00Z", "", "", "", "", "" },
                new string[] { "P-100", "P-9002", "USD", "-25.00", "2024-01-15T12:00:00Z", "", "F-1", "", "", "" });
            ExportColumnMap map = ExportColumnMapLoader.LoadFile(ColumnMapLocator.Find("processor-payouts.json"));

            ExportColumnException exception = Assert.Throws<ExportColumnException>(() => new ExportCsvReader(map).Read(new StringReader(csv)));

            Assert.Contains("FeeAmount", exception.Message);
            Assert.Contains("row 3", exception.Message);
        }

        /// <summary>Proves a DST gap time is rejected naming the column and row.</summary>
        [Fact]
        public void BankStatement_RejectsDstGapTimeWithColumnAndRow()
        {
            string csv = BuildCsv(
                new string[] { "Date", "AccountId", "Currency", "Amount", "Description", "AccountNumber" },
                new string[] { "2024-03-10T02:30:00", "ACC-1", "USD", "1.00", "Gap", "" });
            ExportColumnMap map = ExportColumnMapLoader.LoadFile(ColumnMapLocator.Find("bank-statements.json"));

            ExportColumnException exception = Assert.Throws<ExportColumnException>(() => new ExportCsvReader(map).Read(new StringReader(csv)));

            Assert.Contains("Date", exception.Message);
            Assert.Contains("DST gap", exception.Message);
            Assert.Contains("row 2", exception.Message);
        }

        /// <summary>Proves a DST overlap time is rejected naming the column and row.</summary>
        [Fact]
        public void BankStatement_RejectsDstAmbiguousTimeWithColumnAndRow()
        {
            string csv = BuildCsv(
                new string[] { "Date", "AccountId", "Currency", "Amount", "Description", "AccountNumber" },
                new string[] { "2024-11-03T01:30:00", "ACC-1", "USD", "1.00", "Overlap", "" });
            ExportColumnMap map = ExportColumnMapLoader.LoadFile(ColumnMapLocator.Find("bank-statements.json"));

            ExportColumnException exception = Assert.Throws<ExportColumnException>(() => new ExportCsvReader(map).Read(new StringReader(csv)));

            Assert.Contains("Date", exception.Message);
            Assert.Contains("ambiguous", exception.Message);
            Assert.Contains("row 2", exception.Message);
        }

        /// <summary>Proves the streaming reader produces the same records as the buffered reader.</summary>
        [Fact]
        public async Task ExportCsvReader_ReadAsyncRecords_ProducesSameRecordsAsBuffered()
        {
            string csv = BuildCsv(
                new string[] { "ProcessorId", "PayoutId", "Currency", "PayoutAmount", "PayoutDate", "CardNumber", "FeeId", "FeeAmount", "RefundId", "RefundAmount" },
                new string[] { "P-100", "P-9001", "USD", "1000.50", "2024-01-15T12:00:00Z", "", "", "", "", "" },
                new string[] { "P-100", "P-9002", "USD", "-25.00", "2024-01-15T12:00:00Z", "", "F-1", "-10.00", "", "" });
            ExportColumnMap map = ExportColumnMapLoader.LoadFile(ColumnMapLocator.Find("processor-payouts.json"));
            ExportCsvReader reader = new ExportCsvReader(map);
            ExportSourceReadResult buffered = await reader.ReadAsync(new StringReader(csv));

            List<ExportRecord> streamed = new List<ExportRecord>();
            await foreach (ExportRecord record in reader.ReadAsyncRecords(new StringReader(csv)))
            {
                streamed.Add(record);
            }

            Assert.Equal(buffered.Records.Count, streamed.Count);
            for (int index = 0; index < streamed.Count; index++)
            {
                Assert.Equal(buffered.Records[index].Amount, streamed[index].Amount);
                Assert.Equal(buffered.Records[index].Currency, streamed[index].Currency);
                Assert.Equal(buffered.Records[index].RecordId, streamed[index].RecordId);
            }
        }

        /// <summary>Builds CSV text from rows of cells.</summary>
        private static string BuildCsv(params string[][] rows)
        {
            StringBuilder builder = new StringBuilder();
            for (int rowIndex = 0; rowIndex < rows.Length; rowIndex++)
            {
                for (int columnIndex = 0; columnIndex < rows[rowIndex].Length; columnIndex++)
                {
                    if (columnIndex > 0)
                    {
                        builder.Append(',');
                    }

                    builder.Append(rows[rowIndex][columnIndex]);
                }

                builder.Append("\r\n");
            }

            return builder.ToString();
        }

        /// <summary>Computes the exact sum of the record amounts for one currency.</summary>
        private static decimal TotalForCurrency(IReadOnlyList<ExportRecord> records, string currency)
        {
            decimal total = 0m;
            for (int index = 0; index < records.Count; index++)
            {
                if (string.Equals(records[index].Currency, currency, StringComparison.Ordinal))
                {
                    total += records[index].Amount;
                }
            }

            return total;
        }

        /// <summary>Collects every string value carried by the records.</summary>
        private static IEnumerable<string> AllStringValues(IReadOnlyList<ExportRecord> records)
        {
            for (int index = 0; index < records.Count; index++)
            {
                ExportRecord record = records[index];
                if (record.ProviderId != null)
                {
                    yield return record.ProviderId;
                }

                if (record.RecordId != null)
                {
                    yield return record.RecordId;
                }

                if (record.Currency != null)
                {
                    yield return record.Currency;
                }
            }
        }
    }
}
