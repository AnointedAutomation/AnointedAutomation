// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Adapter.Excel;
using AnointedAutomation.ETL;
using ClosedXML.Excel;
using Xunit;

namespace AnointedAutomation.Adapter.Excel.Tests
{
    /// <summary>Tests for the Excel target adapter.</summary>
    public sealed class ExcelTargetAdapterTests
    {
        /// <summary>Proves the target supports read, write and upsert but not transactions.</summary>
        [Fact]
        public void Capabilities_ReadWriteUpsert_NoTransactions()
        {
            string path = CreateEmptyWorkbook();
            try
            {
                ExcelTargetAdapter target = new ExcelTargetAdapter(path, "Contacts", "Id");
                Assert.True(target.Capabilities.CanRead);
                Assert.True(target.Capabilities.CanWrite);
                Assert.True(target.Capabilities.CanUpsert);
                Assert.True(target.Capabilities.CanReadBack);
                Assert.False(target.Capabilities.SupportsTransactions);
                Assert.Equal("Excel", target.Name);
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves schema discovery returns headers from an existing worksheet.</summary>
        [Fact]
        public async Task DiscoverSchema_MissingFile_ReturnsEmptySchema()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                ExcelTargetAdapter target = new ExcelTargetAdapter(path, "Contacts", "Id");
                DataSchema schema = await target.DiscoverSchemaAsync(CancellationToken.None);

                Assert.Equal("Contacts", schema.Name);
                Assert.Empty(schema.Fields);
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves schema discovery returns headers from an existing worksheet.</summary>
        [Fact]
        public async Task DiscoverSchema_ReadsHeaders_FromExistingSheet()
        {
            string path = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = "Name";
                sheet.Cell(1, 3).Value = "Active";
            });

            try
            {
                ExcelTargetAdapter target = new ExcelTargetAdapter(path, "Contacts", "Id");
                DataSchema schema = await target.DiscoverSchemaAsync(CancellationToken.None);

                Assert.Equal("Contacts", schema.Name);
                Assert.Equal(3, schema.Fields.Count);
                TestHelpers.AssertField(schema, "Id", FieldType.String, false);
                TestHelpers.AssertField(schema, "Name", FieldType.String, false);
                TestHelpers.AssertField(schema, "Active", FieldType.String, false);
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves an empty file path is rejected.</summary>
        [Fact]
        public void EmptyFilePath_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ExcelTargetAdapter(string.Empty, "Contacts", "Id"));
            Assert.Throws<ArgumentException>(() => new ExcelTargetAdapter("   ", "Contacts", "Id"));
        }

        /// <summary>Proves an empty key column name is rejected.</summary>
        [Fact]
        public void EmptyKeyColumn_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ExcelTargetAdapter("x.xlsx", "Contacts", string.Empty));
            Assert.Throws<ArgumentException>(() => new ExcelTargetAdapter("x.xlsx", "Contacts", "   "));
        }

        /// <summary>Proves FindByKey returns the matching row.</summary>
        [Fact]
        public async Task FindByKey_ExistingKey_ReturnsRow()
        {
            string path = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = "Name";
                sheet.Cell(2, 1).Value = "1";
                sheet.Cell(2, 2).Value = "Ada";
            });

            try
            {
                ExcelTargetAdapter target = new ExcelTargetAdapter(path, "Contacts", "Id");
                JsonObject? found = await target.FindByKeyAsync("1", CancellationToken.None);

                Assert.NotNull(found);
                var idValue = found["Id"]!;
                var nameValue = found["Name"]!;
                Assert.Equal("1", idValue.ToString());
                Assert.Equal("Ada", nameValue.ToString());
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves FindByKey returns null when the key does not exist.</summary>
        [Fact]
        public async Task FindByKey_MissingFile_ReturnsNull()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                ExcelTargetAdapter target = new ExcelTargetAdapter(path, "Contacts", "Id");
                JsonObject? found = await target.FindByKeyAsync("1", CancellationToken.None);
                Assert.Null(found);
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves FindByKey returns null when the key does not exist.</summary>
        [Fact]
        public async Task FindByKey_MissingKey_ReturnsNull()
        {
            string path = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = "Name";
                sheet.Cell(2, 1).Value = "1";
                sheet.Cell(2, 2).Value = "Ada";
            });

            try
            {
                ExcelTargetAdapter target = new ExcelTargetAdapter(path, "Contacts", "Id");
                JsonObject? found = await target.FindByKeyAsync("99", CancellationToken.None);
                Assert.Null(found);
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves Insert fails when the key already exists.</summary>
        [Fact]
        public async Task Insert_ExistingKey_Fails()
        {
            string path = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = "Name";
                sheet.Cell(2, 1).Value = "1";
                sheet.Cell(2, 2).Value = "Ada";
            });

            try
            {
                ExcelTargetAdapter target = new ExcelTargetAdapter(path, "Contacts", "Id");
                JsonObject row = new JsonObject
                {
                    ["Id"] = "1",
                    ["Name"] = "Grace"
                };

                WriteReceipt receipt = await target.WriteAsync("1", row, ApplyMode.Insert, CancellationToken.None);
                Assert.Equal(WriteStatus.Failed, receipt.Status);
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves Insert without the key column fails.</summary>
        [Fact]
        public async Task Insert_MissingKeyColumn_Throws()
        {
            string path = CreateEmptyWorkbook();
            try
            {
                ExcelTargetAdapter target = new ExcelTargetAdapter(path, "Contacts", "Id", overwriteExisting: true);
                JsonObject row = new JsonObject
                {
                    ["Name"] = "Ada"
                };

                await Assert.ThrowsAsync<InvalidOperationException>(() => target.WriteAsync("1", row, ApplyMode.Insert, CancellationToken.None));
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves Insert writes a new row and it can be read back.</summary>
        [Fact]
        public async Task Insert_WritesRow_ReadableByKey()
        {
            string path = CreateEmptyWorkbook();
            try
            {
                ExcelTargetAdapter target = new ExcelTargetAdapter(path, "Contacts", "Id", overwriteExisting: true);
                JsonObject row = new JsonObject
                {
                    ["Id"] = "1",
                    ["Name"] = "Ada",
                    ["Active"] = true
                };

                WriteReceipt receipt = await target.WriteAsync("1", row, ApplyMode.Insert, CancellationToken.None);
                Assert.Equal(WriteStatus.Applied, receipt.Status);

                JsonObject? found = await target.FindByKeyAsync("1", CancellationToken.None);
                Assert.NotNull(found);
                var idValue = found["Id"]!;
                var nameValue = found["Name"]!;
                var activeValue = found["Active"]!;
                Assert.Equal("1", idValue.ToString());
                Assert.Equal("Ada", nameValue.ToString());
                Assert.Equal("true", activeValue.ToString());
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves an invalid sheet name is rejected.</summary>
        [Fact]
        public void InvalidSheetName_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ExcelTargetAdapter("x.xlsx", "Bad/Name", "Id"));
            Assert.Throws<ArgumentException>(() => new ExcelTargetAdapter("x.xlsx", "Bad*Name", "Id"));
            Assert.Throws<ArgumentException>(() => new ExcelTargetAdapter("x.xlsx", "Bad:Name", "Id"));
            Assert.Throws<ArgumentException>(() => new ExcelTargetAdapter("x.xlsx", "Bad?Name", "Id"));
            Assert.Throws<ArgumentException>(() => new ExcelTargetAdapter("x.xlsx", "Bad[Name", "Id"));
            Assert.Throws<ArgumentException>(() => new ExcelTargetAdapter("x.xlsx", "Bad]Name", "Id"));
            Assert.Throws<ArgumentException>(() => new ExcelTargetAdapter("x.xlsx", "Bad\\Name", "Id"));
        }

        /// <summary>Proves writing to a file locked by another process fails gracefully instead of crashing.</summary>
        [Fact]
        public async Task LockedFile_WriteFailsGracefully()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".xlsx");
            using (XLWorkbook workbook = new XLWorkbook())
            {
                workbook.AddWorksheet("Contacts");
                workbook.SaveAs(path);
            }

            FileStream lockStream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                try
                {
                    ExcelTargetAdapter target = new ExcelTargetAdapter(path, "Contacts", "Id", overwriteExisting: true);
                    JsonObject row = new JsonObject { ["Id"] = "1", ["Name"] = "Ada" };
                    WriteReceipt receipt = await target.WriteAsync("1", row, ApplyMode.Insert, CancellationToken.None);
                    Assert.Equal(WriteStatus.Failed, receipt.Status);
                }
                finally
                {
                    await lockStream.DisposeAsync();
                    DeleteFile(path);
                }
        }

        /// <summary>Proves a non-.xlsx extension is rejected.</summary>
        [Fact]
        public void NonXlsxExtension_Throws()
        {
            Assert.Throws<NotSupportedException>(() => new ExcelTargetAdapter("x.csv", "Contacts", "Id"));
        }

        /// <summary>Proves a workbook path outside the allowed root is rejected.</summary>
        [Fact]
        public void OutsideSelectedRoot_Throws()
        {
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                string outside = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".xlsx");
                Assert.Throws<UnauthorizedAccessException>(() => new ExcelTargetAdapter(outside, "Contacts", "Id", allowedRoot: root));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>Proves a written row reads back with exact values, including leading zeros and booleans.</summary>
        [Fact]
        public async Task RoundTrip_WritesAndReadsBackExactRows()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                ExcelTargetAdapter target = new ExcelTargetAdapter(path, "Contacts", "Id", overwriteExisting: true);
                string firstKey = "007";
                string secondKey = "1";
                JsonObject firstRow = new JsonObject { ["Id"] = firstKey, ["Name"] = "Bond", ["Active"] = true };
                JsonObject secondRow = new JsonObject { ["Id"] = secondKey, ["Name"] = "Ada", ["Active"] = false };

                WriteReceipt firstReceipt = await target.WriteAsync(firstKey, firstRow, ApplyMode.Insert, CancellationToken.None);
                Assert.Equal(WriteStatus.Applied, firstReceipt.Status);
                WriteReceipt secondReceipt = await target.WriteAsync(secondKey, secondRow, ApplyMode.Insert, CancellationToken.None);
                Assert.Equal(WriteStatus.Applied, secondReceipt.Status);

                ExcelSourceAdapter source = new ExcelSourceAdapter(path, "Contacts");
                DataSchema schema = await source.DiscoverSchemaAsync(CancellationToken.None);
                Assert.Equal(3, schema.Fields.Count);

                List<JsonObject> records = new List<JsonObject>();
                await foreach (SourceRecord record in source.ReadAsync(CancellationToken.None))
                {
                    records.Add(record.Data);
                }

                Assert.Equal(2, records.Count);

                JsonObject first = records.Single(r => string.Equals(r["Id"]!.GetValue<string>(), firstKey, StringComparison.Ordinal));
                Assert.Equal(firstKey, first["Id"]!.GetValue<string>());
                Assert.Equal("Bond", first["Name"]!.GetValue<string>());
                Assert.Equal("true", first["Active"]!.ToString());

                JsonObject second = records.Single(r => string.Equals(r["Id"]!.GetValue<string>(), secondKey, StringComparison.Ordinal));
                Assert.Equal(secondKey, second["Id"]!.GetValue<string>());
                Assert.Equal("Ada", second["Name"]!.GetValue<string>());
                Assert.Equal("false", second["Active"]!.ToString());
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves Upsert updates an existing row by key.</summary>
        [Fact]
        public async Task Upsert_ExistingKey_UpdatesRow()
        {
            string path = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = "Name";
                sheet.Cell(2, 1).Value = "1";
                sheet.Cell(2, 2).Value = "Ada";
            });

            try
            {
                ExcelTargetAdapter target = new ExcelTargetAdapter(path, "Contacts", "Id", overwriteExisting: true);
                JsonObject row = new JsonObject
                {
                    ["Id"] = "1",
                    ["Name"] = "Grace"
                };

                WriteReceipt receipt = await target.WriteAsync("1", row, ApplyMode.Upsert, CancellationToken.None);
                Assert.Equal(WriteStatus.Applied, receipt.Status);

                JsonObject? found = await target.FindByKeyAsync("1", CancellationToken.None);
                Assert.NotNull(found);
                var nameValue = found["Name"]!;
                Assert.Equal("Grace", nameValue.ToString());
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves Upsert inserts a new row when the key does not exist.</summary>
        [Fact]
        public async Task Upsert_MissingKey_InsertsRow()
        {
            string path = CreateEmptyWorkbook();
            try
            {
                ExcelTargetAdapter target = new ExcelTargetAdapter(path, "Contacts", "Id", overwriteExisting: true);
                JsonObject row = new JsonObject
                {
                    ["Id"] = "1",
                    ["Name"] = "Ada"
                };

                WriteReceipt receipt = await target.WriteAsync("1", row, ApplyMode.Upsert, CancellationToken.None);
                Assert.Equal(WriteStatus.Applied, receipt.Status);

                JsonObject? found = await target.FindByKeyAsync("1", CancellationToken.None);
                Assert.NotNull(found);
                var nameValue = found["Name"]!;
                Assert.Equal("Ada", nameValue.ToString());
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves dates are written and read back as UTC.</summary>
        [Fact]
        public async Task Write_DateTimeUtc_RoundTrips()
        {
            string path = CreateEmptyWorkbook();
            try
            {
                ExcelTargetAdapter target = new ExcelTargetAdapter(path, "Events", "Id", overwriteExisting: true);
                DateTime now = new DateTime(2026, 1, 15, 10, 30, 0, DateTimeKind.Utc);
                JsonObject row = new JsonObject
                {
                    ["Id"] = "1",
                    ["Name"] = "Launch",
                    ["When"] = now.ToString("yyyy-MM-ddTHH:mm:ss.fffffffZ", System.Globalization.CultureInfo.InvariantCulture)
                };

                WriteReceipt receipt = await target.WriteAsync("1", row, ApplyMode.Insert, CancellationToken.None);
                Assert.Equal(WriteStatus.Applied, receipt.Status);

                JsonObject? found = await target.FindByKeyAsync("1", CancellationToken.None);
                Assert.NotNull(found);
                var whenValue = found["When"]!;
                Assert.Equal(now.ToString("yyyy-MM-ddTHH:mm:ss.fffffffZ", System.Globalization.CultureInfo.InvariantCulture), whenValue.ToString());
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves formula-injection-unsafe values are neutralized on write.</summary>
        [Fact]
        public async Task Write_FormulaUnsafe_Neutralized()
        {
            string path = CreateEmptyWorkbook();
            try
            {
                ExcelTargetAdapter target = new ExcelTargetAdapter(path, "Contacts", "Id", overwriteExisting: true);
                JsonObject row = new JsonObject
                {
                    ["Id"] = "1",
                    ["Name"] = "=EVIL()"
                };

                WriteReceipt receipt = await target.WriteAsync("1", row, ApplyMode.Insert, CancellationToken.None);
                Assert.Equal(WriteStatus.Applied, receipt.Status);

                using XLWorkbook workbook = new XLWorkbook(path);
                IXLWorksheet sheet = workbook.Worksheet("Contacts");
                string cellValue = sheet.Cell(2, 2).GetString();
                Assert.StartsWith("\t", cellValue);
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves leading zeros are preserved when written and read back.</summary>
        [Fact]
        public async Task Write_PreservesLeadingZeros()
        {
            string path = CreateEmptyWorkbook();
            try
            {
                ExcelTargetAdapter target = new ExcelTargetAdapter(path, "Contacts", "Id", overwriteExisting: true);
                JsonObject row = new JsonObject
                {
                    ["Id"] = "007",
                    ["Name"] = "Bond"
                };

                WriteReceipt receipt = await target.WriteAsync("007", row, ApplyMode.Insert, CancellationToken.None);
                Assert.Equal(WriteStatus.Applied, receipt.Status);

                JsonObject? found = await target.FindByKeyAsync("007", CancellationToken.None);
                Assert.NotNull(found);
                var idValue = found["Id"]!;
                Assert.Equal("007", idValue.ToString());
            }
            finally
            {
                DeleteFile(path);
            }
        }

        private static string CreateEmptyWorkbook()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".xlsx");
            using (XLWorkbook workbook = new XLWorkbook())
            {
                workbook.AddWorksheet("Sheet1");
                workbook.SaveAs(path);
            }

            return path;
        }

        private static void DeleteFile(string path)
        {
            File.Delete(path);
        }
    }
}
