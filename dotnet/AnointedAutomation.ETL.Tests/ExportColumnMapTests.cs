// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Tests for versioned export column maps and their JSON loader.</summary>
    public sealed class ExportColumnMapTests
    {
        /// <summary>Proves the shipped processor payout column map loads with its records, properties and sensitive columns.</summary>
        [Fact]
        public void LoadShippedProcessorPayoutsMap_HasExpectedColumns()
        {
            ExportColumnMap map = ExportColumnMapLoader.LoadFile(ColumnMapLocator.Find("processor-payouts.json"));

            Assert.Equal("processor-payouts", map.Name);
            Assert.Equal("1", map.Version);
            Assert.Equal("ProcessorPayout", map.Source);
            Assert.Equal(10, map.Columns.Count);

            ExportColumn feeId = map.Columns[6];
            Assert.Equal("FeeId", feeId.Name);
            Assert.Equal(ExportRecordKind.Fee, feeId.RecordKind);
            Assert.Equal("RecordId", feeId.Property);
            Assert.False(feeId.Required);
            Assert.False(feeId.Sensitive);

            ExportColumn cardNumber = map.Columns[5];
            Assert.Equal("CardNumber", cardNumber.Name);
            Assert.True(cardNumber.Sensitive);
            Assert.Null(cardNumber.RecordKind);
            Assert.Null(cardNumber.Property);
        }

        /// <summary>Proves a column without a name is rejected.</summary>
        [Fact]
        public void Load_RejectsColumnWithoutName()
        {
            const string json = "{\"name\":\"m\",\"version\":\"1\",\"source\":\"s\",\"columns\":[{\"record\":\"Payout\",\"property\":\"Amount\"}]}";

            Assert.Throws<ExportColumnException>(() => ExportColumnMapLoader.Load(json));
        }

        /// <summary>Proves an unknown record kind is rejected.</summary>
        [Fact]
        public void Load_RejectsUnknownRecordKind()
        {
            const string json = "{\"name\":\"m\",\"version\":\"1\",\"source\":\"s\",\"columns\":[{\"name\":\"X\",\"record\":\"Widget\",\"property\":\"Amount\"}]}";

            Assert.Throws<ExportColumnException>(() => ExportColumnMapLoader.Load(json));
        }

        /// <summary>Proves a sensitive column must not map to a record.</summary>
        [Fact]
        public void Load_RejectsSensitiveColumnThatMapsToRecord()
        {
            const string json = "{\"name\":\"m\",\"version\":\"1\",\"source\":\"s\",\"columns\":[{\"name\":\"X\",\"record\":\"Payout\",\"property\":\"Amount\",\"sensitive\":true}]}";

            Assert.Throws<ArgumentException>(() => ExportColumnMapLoader.Load(json));
        }

        /// <summary>Proves a required column must map to a record property.</summary>
        [Fact]
        public void Load_RejectsRequiredColumnWithoutRecord()
        {
            const string json = "{\"name\":\"m\",\"version\":\"1\",\"source\":\"s\",\"columns\":[{\"name\":\"X\",\"required\":true}]}";

            Assert.Throws<ArgumentException>(() => ExportColumnMapLoader.Load(json));
        }

        /// <summary>Proves a record property must be one of the neutral record properties.</summary>
        [Fact]
        public void Load_RejectsUnknownRecordProperty()
        {
            const string json = "{\"name\":\"m\",\"version\":\"1\",\"source\":\"s\",\"columns\":[{\"name\":\"X\",\"record\":\"Payout\",\"property\":\"Nope\"}]}";

            Assert.Throws<ArgumentException>(() => ExportColumnMapLoader.Load(json));
        }

        /// <summary>Proves duplicate column names are rejected.</summary>
        [Fact]
        public void Load_RejectsDuplicateColumn()
        {
            const string json = "{\"name\":\"m\",\"version\":\"1\",\"source\":\"s\",\"columns\":[{\"name\":\"X\"},{\"name\":\"X\"}]}";

            Assert.Throws<ArgumentException>(() => ExportColumnMapLoader.Load(json));
        }

        /// <summary>Proves only a Date column may declare a time zone.</summary>
        [Fact]
        public void Load_RejectsTimeZoneOnNonDateColumn()
        {
            const string json = "{\"name\":\"m\",\"version\":\"1\",\"source\":\"s\",\"columns\":[{\"name\":\"X\",\"record\":\"Payout\",\"property\":\"Amount\",\"timeZone\":\"UTC\"}]}";

            Assert.Throws<ArgumentException>(() => ExportColumnMapLoader.Load(json));
        }

        /// <summary>Proves an unknown time zone id is rejected.</summary>
        [Fact]
        public void Load_RejectsUnknownTimeZone()
        {
            const string json = "{\"name\":\"m\",\"version\":\"1\",\"source\":\"s\",\"columns\":[{\"name\":\"D\",\"record\":\"Payout\",\"property\":\"Date\",\"timeZone\":\"Mars/Olympus\"}]}";

            Assert.Throws<ArgumentException>(() => ExportColumnMapLoader.Load(json));
        }
    }
}
