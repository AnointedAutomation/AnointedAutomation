// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Tests for the neutral export records.</summary>
    public sealed class ExportRecordsTests
    {
        /// <summary>Proves a record keeps its kind, ids, currency, decimal amount and offset date.</summary>
        [Fact]
        public void Record_KeepsKindIdsCurrencyAmountAndDate()
        {
            DateTimeOffset date = new DateTimeOffset(2024, 1, 15, 12, 0, 0, TimeSpan.Zero);
            ExportRecord record = new ExportRecord(ExportRecordKind.Payment, "P-100", "T-1", "USD", -12.5m, date);

            Assert.Equal(ExportRecordKind.Payment, record.Kind);
            Assert.Equal("P-100", record.ProviderId);
            Assert.Equal("T-1", record.RecordId);
            Assert.Equal("USD", record.Currency);
            Assert.Equal(-12.5m, record.Amount);
            Assert.Equal(date, record.Date);
        }

        /// <summary>Proves an unknown record kind is rejected.</summary>
        [Fact]
        public void Record_RejectsUnknownKind()
        {
            Assert.Throws<ArgumentException>(() => new ExportRecord(ExportRecordKind.Unknown, null, null, null, 0m, null));
        }
    }
}
